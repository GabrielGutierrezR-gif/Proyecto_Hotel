using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IReporteLN
    {
        Task<Respuesta<DashboardDto>> DashboardAsync(CancellationToken ct = default);
        Task<Respuesta<ResultadoReporte<OcupacionDiaDto>>> OcupacionAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
        Task<Respuesta<ResultadoReporte<IngresoDiaDto>>> IngresosAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default);
        Task<Respuesta<ResultadoReporte<PlatilloVendidoDto>>> PlatillosMasVendidosAsync(DateOnly desde, DateOnly hasta, int top, CancellationToken ct = default);
        Task<Respuesta<ResultadoReporte<EstadoHabitacionReporteDto>>> EstadoHabitacionesAsync(CancellationToken ct = default);
        Task<Respuesta<ResultadoReporte<ClienteFrecuenteDto>>> ClientesFrecuentesAsync(int top, CancellationToken ct = default);
        Task<Respuesta<ResultadoReporte<ReservacionReporteDto>>> ReservacionesAsync(DateOnly desde, DateOnly hasta, string? estado, CancellationToken ct = default);
    }
}
