using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IReservacionLN
    {
        // Calcula el precio sin guardar nada
        Task<Respuesta<CotizacionDto>> CotizarAsync(ReservacionRequestDto request, UsuarioActualDto usuario);

        Task<Respuesta<ReservacionDetalleDto>> CrearAsync(ReservacionRequestDto request, UsuarioActualDto usuario);
        Task<Respuesta<Paginado<ReservacionResumenDto>>> ListarAsync(FiltroReservacionesDto filtro, CancellationToken ct = default);
        Task<Respuesta<List<ReservacionResumenDto>>> ListarMiasAsync(UsuarioActualDto usuario, CancellationToken ct = default);
        Task<Respuesta<ReservacionDetalleDto>> ObtenerPorIdAsync(int id, UsuarioActualDto usuario, CancellationToken ct = default);
        Task<Respuesta<ReservacionDetalleDto>> ObtenerPorCodigoAsync(string codigo, UsuarioActualDto usuario, CancellationToken ct = default);
        Task<Respuesta<ReservacionDetalleDto>> ConfirmarAsync(int id, CambioEstadoReservacionDto request, UsuarioActualDto usuario);
        Task<Respuesta<ReservacionDetalleDto>> CancelarAsync(int id, CancelarReservacionDto request, UsuarioActualDto usuario);

        // Actualiza una reservación existente (fechas, habitaciones, descuento, observaciones)
        Task<Respuesta<ReservacionDetalleDto>> ActualizarAsync(int id, ActualizarReservacionDto request, UsuarioActualDto usuario, CancellationToken ct = default);
    }
}