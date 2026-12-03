using System.Text.Json;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_API.Middleware
{
    // Atrapa cualquier excepción no controlada y devuelve siempre el mismo formato JSON (Respuesta<object>).
    // El detalle técnico (StackTrace) solo se muestra en Development.
    public class ManejoErroresMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ManejoErroresMiddleware> _logger;
        private readonly IHostEnvironment _env;

        public ManejoErroresMiddleware(RequestDelegate next, ILogger<ManejoErroresMiddleware> logger, IHostEnvironment env)
        {
            _next = next;
            _logger = logger;
            _env = env;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                // El cliente canceló la petición: no es un error del servidor
                _logger.LogInformation("Petición cancelada por el cliente: {Metodo} {Ruta}", context.Request.Method, context.Request.Path);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Conflicto de concurrencia en {Metodo} {Ruta}", context.Request.Method, context.Request.Path);
                await EscribirAsync(context, StatusCodes.Status409Conflict,
                    "Otra persona modificó este registro al mismo tiempo. Vuelve a cargarlo e inténtalo de nuevo.", ex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no controlado en {Metodo} {Ruta}", context.Request.Method, context.Request.Path);
                await EscribirAsync(context, StatusCodes.Status500InternalServerError,
                    "Ocurrió un error inesperado en el servidor.", ex);
            }
        }

        private async Task EscribirAsync(HttpContext context, int codigo, string mensaje, Exception ex)
        {
            if (context.Response.HasStarted) return;

            var errores = new List<string>();
            if (_env.IsDevelopment())
            {
                errores.Add(ex.GetBaseException().Message);
                errores.Add(ex.StackTrace ?? string.Empty);
            }

            context.Response.Clear();
            context.Response.StatusCode = codigo;
            context.Response.ContentType = "application/json";

            var cuerpo = new Respuesta<object> { Exito = false, Mensaje = mensaje, Errores = errores };
            await context.Response.WriteAsync(JsonSerializer.Serialize(cuerpo, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
    }
}
