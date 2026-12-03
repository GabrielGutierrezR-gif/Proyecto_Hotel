using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IClienteLN
    {
        Task<Respuesta<List<ClienteDto>>> ListarAsync(FiltroClientesDto filtro);
        Task<Respuesta<ClienteDto>> ObtenerPorIdAsync(int id);
        Task<Respuesta<ClienteDto>> BuscarPorDocumentoAsync(int tipoDocumentoId, string numeroDocumento);
        Task<Respuesta<ClienteDto>> CrearAsync(GuardarClienteDto request);
        Task<Respuesta<ClienteDto>> EditarAsync(int id, GuardarClienteDto request);
        Task<Respuesta<bool>> DesactivarAsync(int id);
        Task<Respuesta<List<TipoDocumentoDto>>> ListarTiposDocumentoAsync();
        Task<Respuesta<List<TipoClienteDto>>> ListarTiposClienteAsync();

        // Perfil propio (huésped): solo puede ver y editar SU cliente
        Task<Respuesta<PerfilDto>> ObtenerPerfilAsync(int usuarioId);
        Task<Respuesta<PerfilDto>> GuardarMiClienteAsync(int usuarioId, GuardarClienteDto request);

        // Personal: vincular un cliente existente con una cuenta de usuario
        Task<Respuesta<ClienteDto>> VincularUsuarioAsync(int clienteId, int usuarioId, int? hechoPor);
    }
}
