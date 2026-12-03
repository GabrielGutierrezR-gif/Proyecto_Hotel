using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    public class TipoHabitacionLN : ITipoHabitacionLN
    {
        private readonly HotelDbContext _context;

        public TipoHabitacionLN(HotelDbContext context)
        {
            _context = context;
        }

        public async Task<Respuesta<List<TipoHabitacionDto>>> ListarAsync(bool soloActivos)
        {
            var query = _context.TiposHabitacions.AsNoTracking();

            if (soloActivos)
                query = query.Where(t => t.Activo);

            var tipos = await query
                .OrderBy(t => t.PrecioBasePorNoche)
                .Select(t => new TipoHabitacionDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Descripcion = t.Descripcion,
                    CapacidadBaseAdultos = t.CapacidadBaseAdultos,
                    CapacidadMaximaAdultos = t.CapacidadMaximaAdultos,
                    CapacidadMaximaNinos = t.CapacidadMaximaNinos,
                    PrecioBasePorNoche = t.PrecioBasePorNoche,
                    CargoPersonaAdicional = t.CargoPersonaAdicional,
                    Activo = t.Activo,
                    CantidadHabitaciones = t.Habitaciones.Count(h => h.Activo)
                })
                .ToListAsync();

            return Respuesta<List<TipoHabitacionDto>>.Ok(tipos);
        }

        public async Task<Respuesta<TipoHabitacionDto>> ObtenerPorIdAsync(int id)
        {
            var tipo = await _context.TiposHabitacions
                .AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new TipoHabitacionDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Descripcion = t.Descripcion,
                    CapacidadBaseAdultos = t.CapacidadBaseAdultos,
                    CapacidadMaximaAdultos = t.CapacidadMaximaAdultos,
                    CapacidadMaximaNinos = t.CapacidadMaximaNinos,
                    PrecioBasePorNoche = t.PrecioBasePorNoche,
                    CargoPersonaAdicional = t.CargoPersonaAdicional,
                    Activo = t.Activo,
                    CantidadHabitaciones = t.Habitaciones.Count(h => h.Activo)
                })
                .FirstOrDefaultAsync();

            if (tipo == null)
                return Respuesta<TipoHabitacionDto>.NoEncontrado("El tipo de habitación no existe.");

            return Respuesta<TipoHabitacionDto>.Ok(tipo);
        }

        public async Task<Respuesta<TipoHabitacionDto>> CrearAsync(GuardarTipoHabitacionDto request)
        {
            var errores = Validar(request);
            if (errores.Count > 0)
                return Respuesta<TipoHabitacionDto>.Error("Datos inválidos.", errores);

            var nombre = request.Nombre.Trim();
            if (await _context.TiposHabitacions.AnyAsync(t => t.Nombre == nombre))
                return Respuesta<TipoHabitacionDto>.Conflicto($"Ya existe un tipo de habitación llamado '{nombre}'.");

            var tipo = new TiposHabitacion();
            Copiar(request, tipo);

            _context.TiposHabitacions.Add(tipo);
            await _context.SaveChangesAsync();

            var creado = await ObtenerPorIdAsync(tipo.Id);
            creado.Mensaje = "Tipo de habitación creado correctamente.";
            return creado;
        }

        public async Task<Respuesta<TipoHabitacionDto>> EditarAsync(int id, GuardarTipoHabitacionDto request)
        {
            var tipo = await _context.TiposHabitacions.FirstOrDefaultAsync(t => t.Id == id);
            if (tipo == null)
                return Respuesta<TipoHabitacionDto>.NoEncontrado("El tipo de habitación no existe.");

            var errores = Validar(request);
            if (errores.Count > 0)
                return Respuesta<TipoHabitacionDto>.Error("Datos inválidos.", errores);

            var nombre = request.Nombre.Trim();
            if (await _context.TiposHabitacions.AnyAsync(t => t.Nombre == nombre && t.Id != id))
                return Respuesta<TipoHabitacionDto>.Conflicto($"Ya existe otro tipo de habitación llamado '{nombre}'.");

            if (!request.Activo && tipo.Activo
                && await _context.Habitaciones.AnyAsync(h => h.TipoHabitacionId == id && h.Activo))
            {
                return Respuesta<TipoHabitacionDto>.Error("No se puede desactivar: hay habitaciones activas de este tipo.");
            }

            Copiar(request, tipo);
            await _context.SaveChangesAsync();

            var editado = await ObtenerPorIdAsync(id);
            editado.Mensaje = "Tipo de habitación actualizado correctamente.";
            return editado;
        }

        // Reglas iguales a los CHECK de la tabla TiposHabitacion en la BD
        private static List<string> Validar(GuardarTipoHabitacionDto r)
        {
            var errores = new List<string>();
            if (string.IsNullOrWhiteSpace(r.Nombre))
                errores.Add("El nombre es obligatorio.");
            if (r.CapacidadBaseAdultos <= 0)
                errores.Add("La capacidad base de adultos debe ser mayor a 0.");
            if (r.CapacidadMaximaAdultos < r.CapacidadBaseAdultos)
                errores.Add("La capacidad máxima de adultos no puede ser menor que la capacidad base.");
            if (r.CapacidadMaximaNinos < 0)
                errores.Add("La capacidad máxima de niños no puede ser negativa.");
            if (r.PrecioBasePorNoche <= 0)
                errores.Add("El precio base por noche debe ser mayor a 0.");
            if (r.CargoPersonaAdicional < 0)
                errores.Add("El cargo por persona adicional no puede ser negativo.");
            return errores;
        }

        private static void Copiar(GuardarTipoHabitacionDto r, TiposHabitacion t)
        {
            t.Nombre = r.Nombre.Trim();
            t.Descripcion = string.IsNullOrWhiteSpace(r.Descripcion) ? null : r.Descripcion.Trim();
            t.CapacidadBaseAdultos = r.CapacidadBaseAdultos;
            t.CapacidadMaximaAdultos = r.CapacidadMaximaAdultos;
            t.CapacidadMaximaNinos = r.CapacidadMaximaNinos;
            t.PrecioBasePorNoche = r.PrecioBasePorNoche;
            t.CargoPersonaAdicional = r.CargoPersonaAdicional;
            t.Activo = r.Activo;
        }
    }
}
