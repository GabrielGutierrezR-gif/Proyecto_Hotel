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

        public async Task<Respuesta<List<ClienteDto>>> ListarAsync(FiltroClientesDto filtro)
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

            var clientes = await query
                .OrderBy(c => c.Apellidos).ThenBy(c => c.Nombres)
                .Select(AClienteDto)
                .ToListAsync();

            return Respuesta<List<ClienteDto>>.Ok(clientes);
        }

        public async Task<Respuesta<ClienteDto>> ObtenerPorIdAsync(int id)
        {
            var cliente = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.Id == id)
                .Select(AClienteDto)
                .FirstOrDefaultAsync();

            return cliente == null
                ? Respuesta<ClienteDto>.Error("El cliente no existe.")
                : Respuesta<ClienteDto>.Ok(cliente);
        }

        public async Task<Respuesta<ClienteDto>> BuscarPorDocumentoAsync(int tipoDocumentoId, string numeroDocumento)
        {
            var numero = LimpiarDocumento(numeroDocumento);

            var cliente = await _context.Clientes
                .AsNoTracking()
                .Where(c => c.TipoDocumentoId == tipoDocumentoId && c.NumeroDocumento == numero)
                .Select(AClienteDto)
                .FirstOrDefaultAsync();

            return cliente == null
                ? Respuesta<ClienteDto>.Error("No hay ningún cliente registrado con ese documento.")
                : Respuesta<ClienteDto>.Ok(cliente);
        }

        public async Task<Respuesta<List<TipoDocumentoDto>>> ListarTiposDocumentoAsync()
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
                .ToListAsync();

            return Respuesta<List<TipoDocumentoDto>>.Ok(tipos);
        }

        public async Task<Respuesta<List<TipoClienteDto>>> ListarTiposClienteAsync()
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
                .ToListAsync();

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
                return Respuesta<ClienteDto>.Error("El cliente no existe.");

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
                return Respuesta<bool>.Error("El cliente no existe.");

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
