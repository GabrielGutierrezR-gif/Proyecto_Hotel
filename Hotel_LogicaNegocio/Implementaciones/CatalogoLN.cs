using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    public class CatalogoLN : ICatalogoLN
    {
        private readonly HotelDbContext _context;

        public CatalogoLN(HotelDbContext context)
        {
            _context = context;
        }

        public async Task<Respuesta<List<CatalogoItemDto>>> ListarTiposDocumentoAsync(CancellationToken ct = default)
        {
            var items = await _context.TiposDocumentos
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Nombre)
                .Select(t => new CatalogoItemDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Codigo = t.Codigo,
                    Activo = t.Activo
                })
                .ToListAsync(ct);

            return Respuesta<List<CatalogoItemDto>>.Ok(items, "Tipos de documento cargados.");
        }

        public async Task<Respuesta<List<CatalogoItemDto>>> ListarTiposClienteAsync(CancellationToken ct = default)
        {
            var items = await _context.TiposClientes
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Nombre)
                .Select(t => new CatalogoItemDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Activo = t.Activo
                })
                .ToListAsync(ct);

            return Respuesta<List<CatalogoItemDto>>.Ok(items, "Tipos de cliente cargados.");
        }

        public async Task<Respuesta<List<TipoHabitacionCatalogoDto>>> ListarTiposHabitacionAsync(CancellationToken ct = default)
        {
            var items = await _context.TiposHabitacions
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Nombre)
                .Select(t => new TipoHabitacionCatalogoDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Codigo = null,
                    Activo = t.Activo,
                    CapacidadBaseAdultos = t.CapacidadBaseAdultos,
                    CapacidadMaximaAdultos = t.CapacidadMaximaAdultos,
                    CapacidadMaximaNinos = t.CapacidadMaximaNinos,
                    PrecioBasePorNoche = t.PrecioBasePorNoche,
                    CargoPersonaAdicional = t.CargoPersonaAdicional
                })
                .ToListAsync(ct);

            return Respuesta<List<TipoHabitacionCatalogoDto>>.Ok(items, "Tipos de habitación cargados.");
        }
        public async Task<Respuesta<List<EstadoCatalogoDto>>> ListarEstadosAsync(CancellationToken ct = default)
        {
            var items = await _context.Estados
                .AsNoTracking()
                .Where(e => e.Activo)
                .OrderBy(e => e.Entidad)
                .ThenBy(e => e.Nombre)
                .Select(e => new EstadoCatalogoDto
                {
                    Id = e.Id,
                    Entidad = e.Entidad,
                    Codigo = e.Codigo,
                    Nombre = e.Nombre,
                    Descripcion = e.Descripcion,
                    Activo = e.Activo
                })
                .ToListAsync(ct);

            return Respuesta<List<EstadoCatalogoDto>>.Ok(items, "Estados cargados.");
        }

        public async Task<Respuesta<List<TemporadaCatalogoDto>>> ListarTemporadasAsync(CancellationToken ct = default)
        {
            var items = await _context.Temporadas
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.FechaInicio)
                .Select(t => new TemporadaCatalogoDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    TipoTemporada = t.TipoTemporada,
                    FechaInicio = t.FechaInicio,
                    FechaFin = t.FechaFin,
                    PorcentajeAjuste = t.PorcentajeAjuste,
                    PorcentajeRecargoFinSemana = t.PorcentajeRecargoFinSemana,
                    Activo = t.Activo
                })
                .ToListAsync(ct);

            return Respuesta<List<TemporadaCatalogoDto>>.Ok(items, "Temporadas cargadas.");
        }

        public async Task<Respuesta<List<ImpuestoCatalogoDto>>> ListarImpuestosAsync(CancellationToken ct = default)
        {
            var items = await _context.Impuestos
                .AsNoTracking()
                .Where(i => i.Activo)
                .OrderBy(i => i.Nombre)
                .Select(i => new ImpuestoCatalogoDto
                {
                    Id = i.Id,
                    Nombre = i.Nombre,
                    Codigo = i.Codigo,
                    Activo = i.Activo,
                    Porcentaje = i.Porcentaje,
                    AplicaHospedaje = i.AplicaHospedaje,
                    AplicaRestaurante = i.AplicaRestaurante
                })
                .ToListAsync(ct);

            return Respuesta<List<ImpuestoCatalogoDto>>.Ok(items, "Impuestos cargados.");
        }

        public async Task<Respuesta<List<DescuentoCatalogoDto>>> ListarDescuentosAsync(CancellationToken ct = default)
        {
            var items = await _context.Descuentos
                .AsNoTracking()
                .Where(d => d.Activo)
                .OrderBy(d => d.Nombre)
                .Select(d => new DescuentoCatalogoDto
                {
                    Id = d.Id,
                    Nombre = d.Nombre,
                    Codigo = d.Codigo,
                    Activo = d.Activo,
                    TipoValor = d.TipoValor,
                    Valor = d.Valor,
                    FechaInicio = d.FechaInicio,
                    FechaFin = d.FechaFin,
                    AplicaHospedaje = d.AplicaHospedaje,
                    AplicaRestaurante = d.AplicaRestaurante
                })
                .ToListAsync(ct);

            return Respuesta<List<DescuentoCatalogoDto>>.Ok(items, "Descuentos cargados.");
        }
        public async Task<Respuesta<List<AmenidadeCatalogoDto>>> ListarAmenidadesAsync(CancellationToken ct = default)
        {
            var items = await _context.Amenidades
                .AsNoTracking()
                .Where(a => a.Activo)
                .OrderBy(a => a.Nombre)
                .Select(a => new AmenidadeCatalogoDto
                {
                    Id = a.Id,
                    Nombre = a.Nombre,
                    Activo = a.Activo
                })
                .ToListAsync(ct);

            return Respuesta<List<AmenidadeCatalogoDto>>.Ok(items, "Amenidades cargadas.");
        }

        public async Task<Respuesta<List<TipoCamaCatalogoDto>>> ListarTiposCamaAsync(CancellationToken ct = default)
        {
            var items = await _context.TiposCamas
                .AsNoTracking()
                .Where(t => t.Activo)
                .OrderBy(t => t.Nombre)
                .Select(t => new TipoCamaCatalogoDto
                {
                    Id = t.Id,
                    Nombre = t.Nombre,
                    Codigo = null,
                    Activo = t.Activo,
                    CapacidadPersonas = t.CapacidadPersonas
                })
                .ToListAsync(ct);

            return Respuesta<List<TipoCamaCatalogoDto>>.Ok(items, "Tipos de cama cargados.");
        }

        public async Task<Respuesta<List<PoliticaEdadCatalogoDto>>> ListarPoliticasEdadAsync(CancellationToken ct = default)
        {
            var items = await _context.PoliticasEdads
                .AsNoTracking()
                .Where(p => p.Activo)
                .OrderBy(p => p.EdadMinima)
                .Select(p => new PoliticaEdadCatalogoDto
                {
                    Id = p.Id,
                    Nombre = p.Categoria,
                    Codigo = null,
                    Activo = p.Activo,
                    Categoria = p.Categoria,
                    EdadMinima = p.EdadMinima,
                    EdadMaxima = p.EdadMaxima,
                    PorcentajeTarifa = p.PorcentajeTarifa
                })
                .ToListAsync(ct);

            return Respuesta<List<PoliticaEdadCatalogoDto>>.Ok(items, "Políticas de edad cargadas.");
        }
    }
}
