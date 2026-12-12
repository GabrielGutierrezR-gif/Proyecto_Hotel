using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface ICatalogoLN
    {
        // Catálogos simples
        Task<Respuesta<List<CatalogoItemDto>>> ListarTiposDocumentoAsync(CancellationToken ct = default);
        Task<Respuesta<List<CatalogoItemDto>>> ListarTiposClienteAsync(CancellationToken ct = default);
        Task<Respuesta<List<AmenidadeCatalogoDto>>> ListarAmenidadesAsync(CancellationToken ct = default);
        Task<Respuesta<List<TipoCamaCatalogoDto>>> ListarTiposCamaAsync(CancellationToken ct = default);

        // Catálogos enriquecidos
        Task<Respuesta<List<TipoHabitacionCatalogoDto>>> ListarTiposHabitacionAsync(CancellationToken ct = default);
        Task<Respuesta<List<EstadoCatalogoDto>>> ListarEstadosAsync(CancellationToken ct = default);
        Task<Respuesta<List<TemporadaCatalogoDto>>> ListarTemporadasAsync(CancellationToken ct = default);
        Task<Respuesta<List<ImpuestoCatalogoDto>>> ListarImpuestosAsync(CancellationToken ct = default);
        Task<Respuesta<List<DescuentoCatalogoDto>>> ListarDescuentosAsync(CancellationToken ct = default);
        Task<Respuesta<List<PoliticaEdadCatalogoDto>>> ListarPoliticasEdadAsync(CancellationToken ct = default);
    }
}