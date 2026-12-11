using System.Linq.Expressions;
using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    public class ClienteLN : IClienteLN
    {
        private const int EdadMinimaTitular = 18;
        private const string TipoClientePorDefecto = "Regular";

        private readonly HotelDbContext _context;

        public ClienteLN(HotelDbContext context)
        {
            _context = context;
        }

        // Proyección que EF traduce a SQL (no trae columnas de más)
        private static readonly Expression<Func<Cliente, ClienteDto>> AClienteDto = c => new ClienteDto
        {
            Id = c.Id,
            TipoDocumentoId = c.TipoDocumentoId,
            TipoDocumento = c.TipoDocumento.Nombre,
            NumeroDocumento = c.NumeroDocumento,
            TipoClienteId = c.TipoClienteId,
            TipoCliente = c.TipoCliente.Nombre,
            PorcentajeDescuento = c.TipoCliente.PorcentajeDescuentoDefault,
            Nombres = c.Nombres,
            Apellidos = c.Apellidos,
            Nacionalidad = c.Nacionalidad,
            FechaNacimiento = c.FechaNacimiento,
            Email = c.Email,
            Telefono = c.Telefono,
            Preferencias = c.Preferencias,
            FechaRegistroUtc = c.FechaRegistroUtc,
            Activo = c.Activo,
            CantidadReservaciones = c.Reservaciones.Count()
        };

        // ------------------------------------------------------------------
        // CONSULTAS
        // ------------------------------------------------------------------

        public async Task<Respuesta<Paginado<ClienteDto>>> ListarAsync(FiltroClientesDto filtro, CancellationToken ct = default)
        {
            var query = _context.Clientes.AsNoTracking();

            if (filtro.SoloActivos)
                query = query.Where(c => c.Activo);

            if (filtro.TipoClienteId.HasValue)
                query = query.Where(c => c.TipoClienteId == filtro.TipoClienteId.Value);

            if (!string.IsNullOrWhiteSpace(filtro.Buscar))
            {
                var texto = filtro.Buscar.Trim();
                query = query.Where(c =>
                    c.Nombres.Contains(texto) ||
                    c.Apellidos.Contains(texto) ||
                    c.Email.Contains(texto) ||
                    c.NumeroDocumento.Contains(texto));
            }

            var total = await query.CountAsync(ct);
            var (pagina, tamano) = Paginado<ClienteDto>.Normalizar(filtro.Pagina, filtro.TamanoPagina);

            var items = await query
                .OrderBy(c => c.Apellidos).ThenBy(c => c.Nombres)
                .Select(AClienteDto)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync(ct);

            return Respuesta<Paginado<ClienteDto>>.Ok(Paginado<ClienteDto>.Crear(items, pagina, tamano, total));
        }

        public async Task<Respuesta<ClienteDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default)
        {
            var cliente = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(AClienteDto)
                .FirstOrDefaultAsync(ct);

            return cliente == null
                ? Respuesta<ClienteDto>.NoEncontrado("El cliente no existe.")
                : Respuesta<ClienteDto>.Ok(cliente);
        }

        public async Task<Respuesta<ClienteDto>> BuscarPorDocumentoAsync(int tipoDocumentoId, string numeroDocumento, CancellationToken ct = default)
        {
            var numero = LimpiarDocumento(numeroDocumento);

            var cliente = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.TipoDocumentoId == tipoDocumentoId && c.NumeroDocumento == numero)
                .Select(AClienteDto)
                .FirstOrDefaultAsync(ct);

            return cliente == null
                ? Respuesta<ClienteDto>.NoEncontrado("No hay ningún cliente registrado con ese documento.")
                : Respuesta<ClienteDto>.Ok(cliente);
        }

        public async Task<Respuesta<List<TipoDocumentoDto>>> ListarTiposDocumentoAsync(CancellationToken ct = default)
        {
            var tipos = await _context.TiposDocumentos
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Id)
                .Select(t => new TipoDocumentoDto
                {
                    Id = t.Id,
                    Codigo = t.Codigo,
                    Nombre = t.Nombre,
                    LongitudMinima = t.LongitudMinima,
                    LongitudMaxima = t.LongitudMaxima
                })
                .ToListAsync(ct);

            return Respuesta<List<TipoDocumentoDto>>.Ok(tipos);
        }

        public async Task<Respuesta<List<TipoClienteDto>>> ListarTiposClienteAsync(CancellationToken ct = default)
        {
            var tipos = await _context.TiposClientes
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Id)
                .Select(t => new TipoClienteDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Descripcion = t.Descripcion,
                    PorcentajeDescuentoDefault = t.PorcentajeDescuentoDefault
                })
                .ToListAsync(ct);

            return Respuesta<List<TipoClienteDto>>.Ok(tipos);
        }

        // ------------------------------------------------------------------
        // CREAR / EDITAR / DESACTIVAR
        // ------------------------------------------------------------------

        public async Task<Respuesta<ClienteDto>> CrearAsync(GuardarClienteDto request)
        {
            var (errores, tipoClienteId) = await ValidarAsync(request, idActual: null);
            if (errores.Count > 0)
                return Respuesta<ClienteDto>.Error("Datos inválidos.", errores);

            var cliente = new Cliente
            {
                FechaRegistroUtc = DateTime.UtcNow,
                Activo = true
            };
            Copiar(request, cliente, tipoClienteId);

            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();

            var creado = await ObtenerPorIdAsync(cliente.Id);
            creado.Mensaje = "Cliente registrado correctamente.";
            return creado;
        }

        public async Task<Respuesta<ClienteDto>> EditarAsync(int id, GuardarClienteDto request)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Id == id);
            if (cliente == null)
                return Respuesta<ClienteDto>.NoEncontrado("El cliente no existe.");

            var (errores, tipoClienteId) = await ValidarAsync(request, idActual: id);
            if (errores.Count > 0)
                return Respuesta<ClienteDto>.Error("Datos inválidos.", errores);

            Copiar(request, cliente, tipoClienteId);
            cliente.Activo = request.Activo;
            await _context.SaveChangesAsync();

            var editado = await ObtenerPorIdAsync(id);
            editado.Mensaje = "Cliente actualizado correctamente.";
            return editado;
        }

        public async Task<Respuesta<bool>> DesactivarAsync(int id)
        {
            var cliente = await _context.Clientes.FirstOrDefaultAsync(c => c.Id == id);
            if (cliente == null)
                return Respuesta<bool>.NoEncontrado("El cliente no existe.");

            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var tieneReservasActivas = await _context.Reservaciones.AnyAsync(r =>
                r.ClienteId == id
                && r.FechaFin >= hoy
                && r.Estado.Codigo != "Cancelada"
                && r.Estado.Codigo != "Completada");

            if (tieneReservasActivas)
                return Respuesta<bool>.Error("No se puede desactivar: el cliente tiene reservaciones activas o futuras.");

            // Borrado lógico para no perder su historial de reservaciones y facturas
            cliente.Activo = false;
            await _context.SaveChangesAsync();

            return Respuesta<bool>.Ok(true, "Cliente desactivado.");
        }

        // ------------------------------------------------------------------
        // PERFIL PROPIO (huésped)
        // ------------------------------------------------------------------

        public async Task<Respuesta<PerfilDto>> ObtenerPerfilAsync(int usuarioId, CancellationToken ct = default)
        {
            var usuario = await _context.Usuarios.AsNoTracking()
                .Include(u => u.Rols)
                .FirstOrDefaultAsync(u => u.Id == usuarioId, ct);
            if (usuario == null)
                return Respuesta<PerfilDto>.NoEncontrado("El usuario no existe.");

            var perfil = new PerfilDto
            {
                UsuarioId = usuario.Id,
                NombreUsuario = usuario.NombreUsuario,
                Email = usuario.Email,
                NombreCompleto = usuario.NombreCompleto,
                Roles = usuario.Rols.Select(r => r.Nombre).ToList()
            };

            if (usuario.ClienteId != null)
                perfil.Cliente = (await ObtenerPorIdAsync(usuario.ClienteId.Value, ct)).Datos;

            return Respuesta<PerfilDto>.Ok(perfil,
                perfil.Cliente == null ? "Completa tus datos de cliente para poder reservar." : "Perfil cargado.");
        }

        // Crea o actualiza el cliente del usuario que inició sesión.
        // El huésped no puede cambiar su tipo de cliente (Regular/VIP...) ni desactivarse.
        public async Task<Respuesta<PerfilDto>> GuardarMiClienteAsync(int usuarioId, GuardarClienteDto request)
        {
            var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Id == usuarioId);
            if (usuario == null)
                return Respuesta<PerfilDto>.NoEncontrado("El usuario no existe.");

            if (usuario.ClienteId == null)
            {
                // Si el personal ya lo había registrado con el MISMO documento y el MISMO correo, se vincula ese cliente
                var numero = LimpiarDocumento(request.NumeroDocumento);
                var email = request.Email.Trim().ToLowerInvariant();
                var existente = await _context.Clientes.FirstOrDefaultAsync(c =>
                    c.TipoDocumentoId == request.TipoDocumentoId && c.NumeroDocumento == numero && c.Email == email);

                if (existente != null)
                {
                    if (await _context.Usuarios.AnyAsync(u => u.ClienteId == existente.Id))
                        return Respuesta<PerfilDto>.Conflicto("Ese cliente ya está vinculado a otra cuenta.");
                    usuario.ClienteId = existente.Id;
                }
                else
                {
                    request.TipoClienteId = null; // siempre Regular
                    var creado = await CrearAsync(request);
                    if (!creado.Exito)
                        return new Respuesta<PerfilDto> { Exito = false, Mensaje = creado.Mensaje, Errores = creado.Errores, TipoError = creado.TipoError };
                    usuario.ClienteId = creado.Datos!.Id;
                }
            }
            else
            {
                var actual = await _context.Clientes.AsNoTracking().FirstAsync(c => c.Id == usuario.ClienteId.Value);
                request.TipoClienteId = actual.TipoClienteId;
                request.Activo = true;
                var editado = await EditarAsync(actual.Id, request);
                if (!editado.Exito)
                    return new Respuesta<PerfilDto> { Exito = false, Mensaje = editado.Mensaje, Errores = editado.Errores, TipoError = editado.TipoError };
            }

            ReglasHotel.Auditar(_context, usuarioId, "ActualizarPerfil", "Clientes", usuario.ClienteId!.Value);
            await _context.SaveChangesAsync();

            var perfil = await ObtenerPerfilAsync(usuarioId);
            perfil.Mensaje = "Perfil guardado.";
            return perfil;
        }

        public async Task<Respuesta<ClienteDto>> VincularUsuarioAsync(int clienteId, int usuarioId, int? hechoPor)
        {
            var cliente = await _context.Clientes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == clienteId);
            if (cliente == null)
                return Respuesta<ClienteDto>.NoEncontrado("El cliente no existe.");

            var usuario = await _context.Usuarios.Include(u => u.Rols).FirstOrDefaultAsync(u => u.Id == usuarioId);
            if (usuario == null)
                return Respuesta<ClienteDto>.NoEncontrado("El usuario no existe.");
            if (!usuario.Rols.Any(r => r.Nombre == "Huesped"))
                return Respuesta<ClienteDto>.Error("Solo se pueden vincular cuentas con rol Huesped.");
            if (usuario.ClienteId != null && usuario.ClienteId != clienteId)
                return Respuesta<ClienteDto>.Conflicto("Ese usuario ya está vinculado a otro cliente.");
            if (await _context.Usuarios.AnyAsync(u => u.ClienteId == clienteId && u.Id != usuarioId))
                return Respuesta<ClienteDto>.Conflicto("Ese cliente ya está vinculado a otra cuenta.");

            usuario.ClienteId = clienteId;
            ReglasHotel.Auditar(_context, hechoPor, "VincularUsuarioCliente", "Clientes", clienteId, $"Usuario {usuarioId}");
            await _context.SaveChangesAsync();

            var dto = await ObtenerPorIdAsync(clienteId);
            dto.Mensaje = $"Cliente vinculado con el usuario {usuario.NombreUsuario}.";
            return dto;
        }

        // ------------------------------------------------------------------
        // AUXILIARES
        // ------------------------------------------------------------------

        private async Task<(List<string> errores, int tipoClienteId)> ValidarAsync(GuardarClienteDto r, int? idActual)
        {
            var errores = new List<string>();
            var numero = LimpiarDocumento(r.NumeroDocumento);
            var email = r.Email.Trim().ToLowerInvariant();

            // Tipo de documento y longitud
            var tipoDoc = await _context.TiposDocumentos.AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == r.TipoDocumentoId && t.Activo);
            if (tipoDoc == null)
                errores.Add("El tipo de documento no existe.");
            else if (numero.Length < tipoDoc.LongitudMinima || numero.Length > tipoDoc.LongitudMaxima)
                errores.Add($"El número de {tipoDoc.Nombre} debe tener entre {tipoDoc.LongitudMinima} y {tipoDoc.LongitudMaxima} caracteres.");

            // Tipo de cliente (por defecto Regular)
            int tipoClienteId = 0;
            if (r.TipoClienteId.HasValue)
            {
                if (await _context.TiposClientes.AnyAsync(t => t.Id == r.TipoClienteId.Value && t.Activo))
                    tipoClienteId = r.TipoClienteId.Value;
                else
                    errores.Add("El tipo de cliente no existe.");
            }
            else
            {
                tipoClienteId = await _context.TiposClientes
                    .Where(t => t.Nombre == TipoClientePorDefecto)
                    .Select(t => t.Id)
                    .FirstOrDefaultAsync();
                if (tipoClienteId == 0)
                    errores.Add("No se encontró el tipo de cliente 'Regular' en la base de datos.");
            }

            // Edad: el titular de las reservaciones debe ser mayor de edad
            var hoy = DateOnly.FromDateTime(DateTime.Today);
            if (r.FechaNacimiento > hoy)
                errores.Add("La fecha de nacimiento no puede ser futura.");
            else if (CalcularEdad(r.FechaNacimiento, hoy) < EdadMinimaTitular)
                errores.Add($"El cliente debe ser mayor de {EdadMinimaTitular} años.");

            // Únicos: documento y email
            if (await _context.Clientes.AnyAsync(c =>
                    c.TipoDocumentoId == r.TipoDocumentoId && c.NumeroDocumento == numero && c.Id != idActual))
                errores.Add("Ya existe un cliente con ese documento.");

            if (await _context.Clientes.AnyAsync(c => c.Email == email && c.Id != idActual))
                errores.Add("Ya existe un cliente con ese correo.");

            return (errores, tipoClienteId);
        }

        private static void Copiar(GuardarClienteDto r, Cliente c, int tipoClienteId)
        {
            c.TipoDocumentoId = r.TipoDocumentoId;
            c.NumeroDocumento = LimpiarDocumento(r.NumeroDocumento);
            c.TipoClienteId = tipoClienteId;
            c.Nombres = r.Nombres.Trim();
            c.Apellidos = r.Apellidos.Trim();
            c.Nacionalidad = r.Nacionalidad.Trim();
            c.FechaNacimiento = r.FechaNacimiento;
            c.Email = r.Email.Trim().ToLowerInvariant();
            c.Telefono = string.IsNullOrWhiteSpace(r.Telefono) ? null : r.Telefono.Trim();
            c.Preferencias = string.IsNullOrWhiteSpace(r.Preferencias) ? null : r.Preferencias.Trim();
        }

        // Quita espacios y guiones: "1-2345-6789" -> "123456789"
        public static string LimpiarDocumento(string numero) =>
            new string((numero ?? string.Empty).Where(ch => !char.IsWhiteSpace(ch) && ch != '-').ToArray()).ToUpperInvariant();

        public static int CalcularEdad(DateOnly nacimiento, DateOnly fecha)
        {
            var edad = fecha.Year - nacimiento.Year;
            if (nacimiento > fecha.AddYears(-edad)) edad--;
            return edad;
        }
    }
}
