using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IEstadiaLN
    {
        Task<Respuesta<EstadiaDto>> CheckInAsync(CheckInDto request, UsuarioActualDto usuario);
        Task<Respuesta<EstadoCuentaDto>> EstadoCuentaCheckOutAsync(int reservacionId, UsuarioActualDto usuario);
        Task<Respuesta<CheckOutResultadoDto>> CheckOutAsync(CheckOutDto request, UsuarioActualDto usuario, bool puedeExonerar);
        Task<Respuesta<List<EstadiaDto>>> ListarActivasAsync();
        Task<Respuesta<List<EstadiaDto>>> ListarMiasAsync(UsuarioActualDto usuario);
        Task<Respuesta<EstadiaDto>> ObtenerPorReservacionAsync(int reservacionId, UsuarioActualDto usuario);
        Task<Respuesta<CargoDto>> RegistrarCargoAsync(int reservacionId, RegistrarCargoDto request, UsuarioActualDto usuario, bool puedeAjustar);
        Task<Respuesta<List<CargoDto>>> ListarCargosAsync(int reservacionId, UsuarioActualDto usuario);
        Task<Respuesta<FacturaDto>> ObtenerFacturaAsync(int facturaId, UsuarioActualDto usuario);
        Task<Respuesta<List<FacturaDto>>> FacturasPorReservacionAsync(int reservacionId, UsuarioActualDto usuario);
    }
}
