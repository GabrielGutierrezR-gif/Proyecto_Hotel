using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IPagoLN
    {
        Task<Respuesta<PagoRegistradoDto>> RegistrarAsync(RegistrarPagoDto request, UsuarioActualDto usuario);
        Task<Respuesta<PagoDto>> ReversarAsync(int pagoId, ReversarPagoDto request, UsuarioActualDto usuario);
        Task<Respuesta<PagosReservacionDto>> ListarPorReservacionAsync(int reservacionId, UsuarioActualDto usuario);
        Task<Respuesta<EstadoCuentaDto>> EstadoCuentaAsync(int reservacionId, UsuarioActualDto usuario);
    }
}
