using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    public class HabitacionLN : IHabitacionLN
    {
        private const string EntidadHabitacion = "Habitacion";
        private const string EstadoInicial = "Disponible";

        // Estados de habitación que impiden reservarla
        private static readonly string[] EstadosNoReservables = { "EnMantenimiento", "Bloqueada" };

        // Estados de reservación que ya NO ocupan la habitación
        private static readonly string[] ReservacionesQueLiberan = { "Cancelada", "Completada" };

        private readonly HotelDbContext _context;

        public HabitacionLN(HotelDbContext context)
        {
            _context = context;
        }

        // ------------------------------------------------------------------
        // CONSULTAS
        // ------------------------------------------------------------------

        public async Task<Respuesta<List<HabitacionDto>>> ListarAsync(FiltroHabitacionesDto filtro)
        {
            var query = QueryConDetalle();

            if (filtro.SoloActivas)
                query = query.Where(h => h.Activo);

            if (filtro.TipoHabitacionId.HasValue)
                query = query.Where(h => h.TipoHabitacionId == filtro.TipoHabitacionId.Value);

            if (filtro.Piso.HasValue)
                query = query.Where(h => h.Piso == filtro.Piso.Value);

            if (!string.IsNullOrWhiteSpace(filtro.CodigoEstado))
                query = query.Where(h => h.Estado.Codigo == filtro.CodigoEstado);

            var habitaciones = await query
                .OrderBy(h => h.Piso).ThenBy(h => h.Numero)
                .ToListAsync();

            return Respuesta<List<HabitacionDto>>.Ok(habitaciones.Select(MapearDto).ToList());
        }

        public async Task<Respuesta<HabitacionDto>> ObtenerPorIdAsync(int id)
        {
            var habitacion = await QueryConDetalle().FirstOrDefaultAsync(h => h.Id == id);

            if (habitacion == null)
                return Respuesta<HabitacionDto>.NoEncontrado("La habitación no existe.");

            return Respuesta<HabitacionDto>.Ok(MapearDto(habitacion));
        }

        public async Task<Respuesta<List<HabitacionDto>>> ListarDisponiblesAsync(FiltroDisponibilidadDto filtro)
        {
            if (filtro.FechaFin <= filtro.FechaInicio)
                return Respuesta<List<HabitacionDto>>.Error("La fecha de salida debe ser posterior a la fecha de entrada.");

            if (filtro.FechaInicio < DateOnly.FromDateTime(DateTime.Today))
                return Respuesta<List<HabitacionDto>>.Error("La fecha de entrada no puede ser en el pasado.");

            var query = QueryConDetalle()
                .Where(h => h.Activo && h.TipoHabitacion.Activo)
                .Where(h => !EstadosNoReservables.Contains(h.Estado.Codigo))
                .Where(h => h.TipoHabitacion.CapacidadMaximaAdultos >= filtro.Adultos
                         && h.TipoHabitacion.CapacidadMaximaNinos >= filtro.Ninos)
                // Sin reservaciones activas que se crucen con las fechas pedidas
                .Where(h => !h.ReservacionHabitaciones.Any(rh =>
                        rh.Reservacion.FechaInicio < filtro.FechaFin
                     && filtro.FechaInicio < rh.Reservacion.FechaFin
                     && !ReservacionesQueLiberan.Contains(rh.Reservacion.Estado.Codigo)));

            if (filtro.TipoHabitacionId.HasValue)
                query = query.Where(h => h.TipoHabitacionId == filtro.TipoHabitacionId.Value);

            if (filtro.PrecioMinimo.HasValue)
                query = query.Where(h => h.PrecioPorNoche >= filtro.PrecioMinimo.Value);
            if (filtro.PrecioMaximo.HasValue)
                query = query.Where(h => h.PrecioPorNoche <= filtro.PrecioMaximo.Value);

            foreach (var amenidadId in filtro.AmenidadIds.Distinct())
                query = query.Where(h => h.Amenidads.Any(a => a.Id == amenidadId));

            query = (filtro.OrdenarPor ?? "precio").ToLowerInvariant() switch
            {
                "precio_desc" => query.OrderByDescending(h => h.PrecioPorNoche).ThenBy(h => h.Numero),
                "capacidad" => query.OrderByDescending(h => h.TipoHabitacion.CapacidadMaximaAdultos + h.TipoHabitacion.CapacidadMaximaNinos).ThenBy(h => h.PrecioPorNoche),
                _ => query.OrderBy(h => h.PrecioPorNoche).ThenBy(h => h.Numero)
            };

            var habitaciones = await query.ToListAsync();

            var mensaje = habitaciones.Count == 0
                ? "No hay habitaciones disponibles para esas fechas."
                : $"{habitaciones.Count} habitación(es) disponible(s).";

            return Respuesta<List<HabitacionDto>>.Ok(habitaciones.Select(MapearDto).ToList(), mensaje);
        }

        public async Task<Respuesta<List<HistorialEstadoHabitacionDto>>> ObtenerHistorialAsync(int id)
        {
            if (!await _context.Habitaciones.AnyAsync(h => h.Id == id))
                return Respuesta<List<HistorialEstadoHabitacionDto>>.NoEncontrado("La habitación no existe.");

            var historial = await _context.HistorialEstadoHabitacions
                .AsNoTracking()
                .Where(x => x.HabitacionId == id)
                .OrderByDescending(x => x.FechaUtc)
                .Select(x => new HistorialEstadoHabitacionDto
                {
                    EstadoAnterior = x.EstadoAnterior.Nombre,
                    EstadoNuevo = x.EstadoNuevo.Nombre,
                    Usuario = x.Usuario != null ? x.Usuario.NombreUsuario : null,
                    Motivo = x.Motivo,
                    FechaUtc = x.FechaUtc
                })
                .ToListAsync();

            return Respuesta<List<HistorialEstadoHabitacionDto>>.Ok(historial);
        }

        public async Task<Respuesta<List<EstadoHabitacionDto>>> ListarEstadosAsync()
        {
            var estados = await _context.Estados
                .AsNoTracking()
                .Where(e => e.Entidad == EntidadHabitacion && e.Activo)
                .OrderBy(e => e.Id)
                .Select(e => new EstadoHabitacionDto { Id = e.Id, Codigo = e.Codigo, Nombre = e.Nombre })
                .ToListAsync();

            return Respuesta<List<EstadoHabitacionDto>>.Ok(estados);
        }

        public async Task<Respuesta<List<AmenidadDto>>> ListarAmenidadesAsync()
        {
            var amenidades = await _context.Amenidades
                .AsNoTracking()
                .Where(a => a.Activo)
                .OrderBy(a => a.Nombre)
                .Select(a => new AmenidadDto { Id = a.Id, Nombre = a.Nombre })
                .ToListAsync();

            return Respuesta<List<AmenidadDto>>.Ok(amenidades);
        }

        // ------------------------------------------------------------------
        // CREAR / EDITAR
        // ------------------------------------------------------------------

        public async Task<Respuesta<HabitacionDto>> CrearAsync(CrearHabitacionDto request)
        {
            var numero = request.Numero.Trim();

            if (await _context.Habitaciones.AnyAsync(h => h.Numero == numero))
                return Respuesta<HabitacionDto>.Conflicto($"Ya existe una habitación con el número {numero}.");

            var tipo = await _context.TiposHabitacions
                .FirstOrDefaultAsync(t => t.Id == request.TipoHabitacionId && t.Activo);
            if (tipo == null)
                return Respuesta<HabitacionDto>.NoEncontrado("El tipo de habitación no existe o está inactivo.");

            var estadoInicial = await _context.Estados
                .FirstOrDefaultAsync(e => e.Entidad == EntidadHabitacion && e.Codigo == EstadoInicial);
            if (estadoInicial == null)
                return Respuesta<HabitacionDto>.Error("No se encontró el estado 'Disponible' en la base de datos.");

            var errores = await ValidarCamasYAmenidadesAsync(request.Camas, request.AmenidadIds);
            if (errores.Count > 0)
                return Respuesta<HabitacionDto>.Error("Datos inválidos.", errores);

            var habitacion = new Habitacione
            {
                Numero = numero,
                Piso = request.Piso,
                TipoHabitacionId = tipo.Id,
                EstadoId = estadoInicial.Id,
                PrecioPorNoche = request.PrecioPorNoche ?? tipo.PrecioBasePorNoche,
                ImagenUrl = string.IsNullOrWhiteSpace(request.ImagenUrl) ? null : request.ImagenUrl.Trim(),
                Activo = true
            };

            await AsignarCamasYAmenidadesAsync(habitacion, request.Camas, request.AmenidadIds);

            _context.Habitaciones.Add(habitacion);
            await _context.SaveChangesAsync();

            var creada = await ObtenerPorIdAsync(habitacion.Id);
            creada.Mensaje = "Habitación creada correctamente.";
            return creada;
        }

        public async Task<Respuesta<HabitacionDto>> EditarAsync(int id, EditarHabitacionDto request)
        {
            var habitacion = await _context.Habitaciones
                .Include(h => h.HabitacionCamas)
                .Include(h => h.Amenidads)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (habitacion == null)
                return Respuesta<HabitacionDto>.NoEncontrado("La habitación no existe.");

            var numero = request.Numero.Trim();
            if (await _context.Habitaciones.AnyAsync(h => h.Numero == numero && h.Id != id))
                return Respuesta<HabitacionDto>.Conflicto($"Ya existe otra habitación con el número {numero}.");

            if (!await _context.TiposHabitacions.AnyAsync(t => t.Id == request.TipoHabitacionId && t.Activo))
                return Respuesta<HabitacionDto>.NoEncontrado("El tipo de habitación no existe o está inactivo.");

            var errores = await ValidarCamasYAmenidadesAsync(request.Camas, request.AmenidadIds);
            if (errores.Count > 0)
                return Respuesta<HabitacionDto>.Error("Datos inválidos.", errores);

            habitacion.Numero = numero;
            habitacion.Piso = request.Piso;
            habitacion.TipoHabitacionId = request.TipoHabitacionId;
            habitacion.PrecioPorNoche = request.PrecioPorNoche;
            habitacion.ImagenUrl = string.IsNullOrWhiteSpace(request.ImagenUrl) ? null : request.ImagenUrl.Trim();
            habitacion.Activo = request.Activo;

            // Camas: actualizar las que siguen, quitar las que ya no vienen y agregar las nuevas
            foreach (var camaActual in habitacion.HabitacionCamas.ToList())
            {
                var camaNueva = request.Camas.FirstOrDefault(c => c.TipoCamaId == camaActual.TipoCamaId);
                if (camaNueva == null)
                    _context.HabitacionCamas.Remove(camaActual);
                else
                    camaActual.Cantidad = camaNueva.Cantidad;
            }
            foreach (var camaNueva in request.Camas.Where(c => habitacion.HabitacionCamas.All(hc => hc.TipoCamaId != c.TipoCamaId)))
            {
                habitacion.HabitacionCamas.Add(new HabitacionCama { TipoCamaId = camaNueva.TipoCamaId, Cantidad = camaNueva.Cantidad });
            }

            // Amenidades: quitar las que ya no vienen y agregar las nuevas
            var amenidadIds = request.AmenidadIds.Distinct().ToList();
            foreach (var amenidad in habitacion.Amenidads.Where(a => !amenidadIds.Contains(a.Id)).ToList())
                habitacion.Amenidads.Remove(amenidad);

            var idsAgregar = amenidadIds.Where(aid => habitacion.Amenidads.All(a => a.Id != aid)).ToList();
            if (idsAgregar.Count > 0)
            {
                var nuevas = await _context.Amenidades.Where(a => idsAgregar.Contains(a.Id)).ToListAsync();
                foreach (var amenidad in nuevas)
                    habitacion.Amenidads.Add(amenidad);
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Respuesta<HabitacionDto>.Conflicto("Otra persona modificó esta habitación al mismo tiempo. Vuelve a cargarla e inténtalo de nuevo.");
            }

            var editada = await ObtenerPorIdAsync(id);
            editada.Mensaje = "Habitación actualizada correctamente.";
            return editada;
        }

        // ------------------------------------------------------------------
        // ESTADO
        // ------------------------------------------------------------------

        public async Task<Respuesta<HabitacionDto>> CambiarEstadoAsync(int id, CambiarEstadoHabitacionDto request, int? usuarioId)
        {
            var habitacion = await _context.Habitaciones.FirstOrDefaultAsync(h => h.Id == id);
            if (habitacion == null)
                return Respuesta<HabitacionDto>.NoEncontrado("La habitación no existe.");

            var nuevoEstado = await _context.Estados.FirstOrDefaultAsync(e =>
                e.Entidad == EntidadHabitacion && e.Codigo == request.CodigoEstado.Trim() && e.Activo);

            if (nuevoEstado == null)
            {
                var validos = await _context.Estados
                    .Where(e => e.Entidad == EntidadHabitacion && e.Activo)
                    .Select(e => e.Codigo)
                    .ToListAsync();
                return Respuesta<HabitacionDto>.Error(
                    "El estado indicado no es válido para habitaciones.",
                    new List<string> { "Estados válidos: " + string.Join(", ", validos) });
            }

            if (habitacion.EstadoId == nuevoEstado.Id)
                return Respuesta<HabitacionDto>.Error($"La habitación ya está en estado '{nuevoEstado.Nombre}'.");

            _context.HistorialEstadoHabitacions.Add(new HistorialEstadoHabitacion
            {
                HabitacionId = habitacion.Id,
                EstadoAnteriorId = habitacion.EstadoId,
                EstadoNuevoId = nuevoEstado.Id,
                UsuarioId = usuarioId,
                Motivo = string.IsNullOrWhiteSpace(request.Motivo) ? null : request.Motivo.Trim(),
                FechaUtc = DateTime.UtcNow
            });

            habitacion.EstadoId = nuevoEstado.Id;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Respuesta<HabitacionDto>.Conflicto("Otra persona cambió esta habitación al mismo tiempo. Inténtalo de nuevo.");
            }

            var actualizada = await ObtenerPorIdAsync(id);
            actualizada.Mensaje = $"Estado cambiado a '{nuevoEstado.Nombre}'.";
            return actualizada;
        }

        public async Task<Respuesta<bool>> DesactivarAsync(int id)
        {
            var habitacion = await _context.Habitaciones.FirstOrDefaultAsync(h => h.Id == id);
            if (habitacion == null)
                return Respuesta<bool>.NoEncontrado("La habitación no existe.");

            var hoy = DateOnly.FromDateTime(DateTime.Today);
            var tieneReservasFuturas = await _context.ReservacionHabitaciones.AnyAsync(rh =>
                rh.HabitacionId == id
                && rh.Reservacion.FechaFin >= hoy
                && !ReservacionesQueLiberan.Contains(rh.Reservacion.Estado.Codigo));

            if (tieneReservasFuturas)
                return Respuesta<bool>.Error("No se puede desactivar: la habitación tiene reservaciones activas o futuras.");

            // Borrado lógico: no se elimina para no perder el historial
            habitacion.Activo = false;
            await _context.SaveChangesAsync();

            return Respuesta<bool>.Ok(true, "Habitación desactivada.");
        }

        // ------------------------------------------------------------------
        // AUXILIARES
        // ------------------------------------------------------------------

        private IQueryable<Habitacione> QueryConDetalle()
        {
            return _context.Habitaciones
                .AsNoTracking()
                .Include(h => h.TipoHabitacion)
                .Include(h => h.Estado)
                .Include(h => h.HabitacionCamas).ThenInclude(hc => hc.TipoCama)
                .Include(h => h.Amenidads)
                .AsSplitQuery();
        }

        private static HabitacionDto MapearDto(Habitacione h) => new()
        {
            Id = h.Id,
            Numero = h.Numero,
            Piso = h.Piso,
            TipoHabitacionId = h.TipoHabitacionId,
            TipoHabitacion = h.TipoHabitacion.Nombre,
            CapacidadMaximaAdultos = h.TipoHabitacion.CapacidadMaximaAdultos,
            CapacidadMaximaNinos = h.TipoHabitacion.CapacidadMaximaNinos,
            EstadoId = h.EstadoId,
            EstadoCodigo = h.Estado.Codigo,
            Estado = h.Estado.Nombre,
            PrecioPorNoche = h.PrecioPorNoche,
            ImagenUrl = h.ImagenUrl,
            Activo = h.Activo,
            Camas = h.HabitacionCamas
                .Select(c => new CamaHabitacionDto { TipoCamaId = c.TipoCamaId, Nombre = c.TipoCama.Nombre, Cantidad = c.Cantidad })
                .ToList(),
            Amenidades = h.Amenidads
                .OrderBy(a => a.Nombre)
                .Select(a => new AmenidadDto { Id = a.Id, Nombre = a.Nombre })
                .ToList()
        };

        private async Task<List<string>> ValidarCamasYAmenidadesAsync(List<CamaRequestDto> camas, List<int> amenidadIds)
        {
            var errores = new List<string>();

            var tiposCama = camas.Select(c => c.TipoCamaId).ToList();
            if (tiposCama.Count != tiposCama.Distinct().Count())
                errores.Add("Hay tipos de cama repetidos; usa 'Cantidad' en lugar de repetirlos.");

            var tiposCamaValidos = await _context.TiposCamas
                .Where(t => tiposCama.Contains(t.Id) && t.Activo)
                .Select(t => t.Id)
                .ToListAsync();
            foreach (var idInvalido in tiposCama.Distinct().Except(tiposCamaValidos))
                errores.Add($"El tipo de cama {idInvalido} no existe o está inactivo.");

            var amenidades = amenidadIds.Distinct().ToList();
            var amenidadesValidas = await _context.Amenidades
                .Where(a => amenidades.Contains(a.Id) && a.Activo)
                .Select(a => a.Id)
                .ToListAsync();
            foreach (var idInvalido in amenidades.Except(amenidadesValidas))
                errores.Add($"La amenidad {idInvalido} no existe o está inactiva.");

            return errores;
        }

        private async Task AsignarCamasYAmenidadesAsync(Habitacione habitacion, List<CamaRequestDto> camas, List<int> amenidadIds)
        {
            foreach (var cama in camas)
            {
                habitacion.HabitacionCamas.Add(new HabitacionCama
                {
                    TipoCamaId = cama.TipoCamaId,
                    Cantidad = cama.Cantidad
                });
            }

            var ids = amenidadIds.Distinct().ToList();
            if (ids.Count > 0)
            {
                var amenidades = await _context.Amenidades.Where(a => ids.Contains(a.Id)).ToListAsync();
                foreach (var amenidad in amenidades)
                    habitacion.Amenidads.Add(amenidad);
            }
        }
    }
}
