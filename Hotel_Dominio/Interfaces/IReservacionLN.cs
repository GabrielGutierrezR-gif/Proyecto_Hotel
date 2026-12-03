using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IReservacionLN
    {
        // Calcula el precio sin guardar nada
        Task<Respuesta<CotizacionDto>> CotizarAsync(ReservacionRequestDto request, UsuarioActualDto usuario);

        Task<Respuesta<ReservacionDetalleDto>> CrearAsync(ReservacionRequestDto request, UsuarioActualDto usuario);
        Task<Respuesta<List<ReservacionResumenDto>>> ListarAsync(FiltroReservacionesDto filtro);
        Task<Respuesta<List<ReservacionResumenDto>>> ListarMiasAsync(UsuarioActualDto usuario);
        Task<Respuesta<ReservacionDetalleDto>> ObtenerPorIdAsync(int id, UsuarioActualDto usuario);
        Task<Respuesta<ReservacionDetalleDto>> ObtenerPorCodigoAsync(string codigo, UsuarioActualDto usuario);
        Task<Respuesta<ReservacionDetalleDto>> ConfirmarAsync(int id, CambioEstadoReservacionDto request, UsuarioActualDto usuario);
        Task<Respuesta<ReservacionDetalleDto>> CancelarAsync(int id, CancelarReservacionDto request, UsuarioActualDto usuario);
    }
}
