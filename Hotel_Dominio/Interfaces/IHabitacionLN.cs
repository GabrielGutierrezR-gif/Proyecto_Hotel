using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IHabitacionLN
    {
        Task<Respuesta<List<HabitacionDto>>> ListarAsync(FiltroHabitacionesDto filtro);
        Task<Respuesta<HabitacionDto>> ObtenerPorIdAsync(int id);
        Task<Respuesta<List<HabitacionDto>>> ListarDisponiblesAsync(FiltroDisponibilidadDto filtro);
        Task<Respuesta<HabitacionDto>> CrearAsync(CrearHabitacionDto request);
        Task<Respuesta<HabitacionDto>> EditarAsync(int id, EditarHabitacionDto request);
        Task<Respuesta<HabitacionDto>> CambiarEstadoAsync(int id, CambiarEstadoHabitacionDto request, int? usuarioId);
        Task<Respuesta<bool>> DesactivarAsync(int id);
        Task<Respuesta<List<HistorialEstadoHabitacionDto>>> ObtenerHistorialAsync(int id);
        Task<Respuesta<List<EstadoHabitacionDto>>> ListarEstadosAsync();
        Task<Respuesta<List<AmenidadDto>>> ListarAmenidadesAsync();
    }
}
