using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IClienteLN
    {
        Task<Respuesta<Paginado<ClienteDto>>> ListarAsync(FiltroClientesDto filtro, CancellationToken ct = default);
        Task<Respuesta<ClienteDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<Respuesta<ClienteDto>> BuscarPorDocumentoAsync(int tipoDocumentoId, string numeroDocumento, CancellationToken ct = default);
        Task<Respuesta<ClienteDto>> CrearAsync(GuardarClienteDto request);
        Task<Respuesta<ClienteDto>> EditarAsync(int id, GuardarClienteDto request);
        Task<Respuesta<bool>> DesactivarAsync(int id);
        Task<Respuesta<List<TipoDocumentoDto>>> ListarTiposDocumentoAsync(CancellationToken ct = default);
        Task<Respuesta<List<TipoClienteDto>>> ListarTiposClienteAsync(CancellationToken ct = default);

        // Perfil propio (huésped): solo puede ver y editar SU cliente
        Task<Respuesta<PerfilDto>> ObtenerPerfilAsync(int usuarioId, CancellationToken ct = default);
        Task<Respuesta<PerfilDto>> GuardarMiClienteAsync(int usuarioId, GuardarClienteDto request);

        // Personal: vincular un cliente existente con una cuenta de usuario
        Task<Respuesta<ClienteDto>> VincularUsuarioAsync(int clienteId, int usuarioId, int? hechoPor);
    }
}