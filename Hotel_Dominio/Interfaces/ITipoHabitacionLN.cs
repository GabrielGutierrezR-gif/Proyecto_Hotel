using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface ITipoHabitacionLN
    {
        Task<Respuesta<List<TipoHabitacionDto>>> ListarAsync(bool soloActivos);
        Task<Respuesta<TipoHabitacionDto>> ObtenerPorIdAsync(int id);
        Task<Respuesta<TipoHabitacionDto>> CrearAsync(GuardarTipoHabitacionDto request);
        Task<Respuesta<TipoHabitacionDto>> EditarAsync(int id, GuardarTipoHabitacionDto request);
    }
}
