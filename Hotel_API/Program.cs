using System.Text;
using System.Text.Json;
using Hotel_AccesoDatos.Contexto;
using Hotel_AccesoDatos.Servicios;
using Hotel_API.Middleware;
using Hotel_Dominio.Interfaces;
using Hotel_LogicaNegocio.Implementaciones;
using Hotel_Utilitarios;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// 1. Base de datos SQL Server
builder.Services.AddDbContext<HotelDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Servicios (Lógica de negocio e infraestructura)
builder.Services.AddScoped<IAuthLN, AuthLN>();
builder.Services.AddScoped<IUsuarioLN, UsuarioLN>();
builder.Services.AddScoped<IHabitacionLN, HabitacionLN>();
builder.Services.AddScoped<ITipoHabitacionLN, TipoHabitacionLN>();
builder.Services.AddScoped<IClienteLN, ClienteLN>();
builder.Services.AddScoped<IReservacionLN, ReservacionLN>();
builder.Services.AddScoped<IPagoLN, PagoLN>();
builder.Services.AddScoped<IEstadiaLN, EstadiaLN>();
builder.Services.AddScoped<IRestauranteLN, RestauranteLN>();
builder.Services.AddScoped<IReporteLN, ReporteLN>();
builder.Services.AddScoped<ICatalogoLN, CatalogoLN>();

// Políticas del hotel (sección "Hotel": HoraCheckOut, PorcentajeLateCheckOut)
builder.Services.AddSingleton(builder.Configuration.GetSection("Hotel").Get<PoliticasHotel>() ?? new PoliticasHotel());

// Correo: configurar en appsettings / user-secrets la sección "Smtp". Si Habilitado = false, solo se registra en el log.
builder.Services.AddSingleton(builder.Configuration.GetSection("Smtp").Get<SmtpOpciones>() ?? new SmtpOpciones());
builder.Services.AddScoped<IEmailServicio, SmtpEmailServicio>();

// 3. Autenticación JWT
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Falta la clave Jwt:Key (configúrala con dotnet user-secrets).");

var jsonWeb = new JsonSerializerOptions(JsonSerializerDefaults.Web);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
            ClockSkew = TimeSpan.Zero
        };

        // 401 y 403 con el mismo formato JSON que el resto de la API
        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                var mensaje = context.AuthenticateFailure is SecurityTokenExpiredException
                    ? "El token expiró. Usa el refresh token para obtener uno nuevo."
                    : "No autenticado. Envía un token válido en el encabezado Authorization: Bearer {token}.";
                await context.Response.WriteAsync(JsonSerializer.Serialize(
                    new Respuesta<object> { Exito = false, Mensaje = mensaje }, jsonWeb));
            },
            OnForbidden = async context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(
                    new Respuesta<object> { Exito = false, Mensaje = "No tienes permiso para realizar esta operación." }, jsonWeb));
            }
        };
    });

// Políticas granulares basadas en los permisos de BD (claim "permiso")
string[] permisosSistema =
{
    "Usuarios.Administrar",
    "Habitaciones.Gestionar",
    "Habitaciones.Estado",
    "Clientes.Gestionar",
    "Reservaciones.Confirmar",
    "Pagos.Registrar",
    "Pagos.Reversar",
    "Estadias.CheckIn",
    "Estadias.CheckOut",
    "Estadias.Ajustes",
    "Restaurante.Menu",
    "Restaurante.Cocina",
    "Reportes.Ver"
};

builder.Services.AddAuthorization(options =>
{
    foreach (var permiso in permisosSistema)
    {
        options.AddPolicy(permiso, policy => policy.RequireClaim("permiso", permiso));
    }
});

// 4. CORS restrictivo: solo los orígenes de Angular e Ionic (se pueden cambiar en appsettings "Cors:Origenes")
var origenes = builder.Configuration.GetSection("Cors:Origenes").Get<string[]>()
    ?? new[] { "http://localhost:4200", "http://localhost:8100", "capacitor://localhost", "http://localhost", "https://localhost" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

// 5. Controladores: los errores de validación ([Required], [Range]...) salen con el formato Respuesta (400)
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errores = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .SelectMany(e => e.Value!.Errors.Select(err =>
                    string.IsNullOrWhiteSpace(err.ErrorMessage) ? $"{e.Key}: valor inválido." : $"{e.Key}: {err.ErrorMessage}"))
                .ToList();

            return new BadRequestObjectResult(Respuesta<object>.Error("Datos inválidos.", errores));
        };
    });

builder.Services.AddEndpointsApiExplorer();

// 6. Swagger con soporte para Bearer Token
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Hotel API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Ingresa el token JWT así: Bearer {tu_token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// Primero el manejo global de errores, para que atrape todo lo de abajo
app.UseMiddleware<ManejoErroresMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// En desarrollo NO se redirige a HTTPS: la web, el navegador y el APK de pruebas llaman por http://...:5069
if (!app.Environment.IsDevelopment())
{
    // app.UseHttpsRedirection();
}
app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();