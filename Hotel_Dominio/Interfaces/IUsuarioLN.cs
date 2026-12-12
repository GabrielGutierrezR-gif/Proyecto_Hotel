using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IUsuarioLN
    {
        Task<Respuesta<List<UsuarioAdminDto>>> ListarAsync(FiltroUsuariosDto filtro, CancellationToken ct = default);
        Task<Respuesta<UsuarioAdminDto>> ObtenerPorIdAsync(int id, CancellationToken ct = default);
        Task<Respuesta<UsuarioAdminDto>> CambiarEstadoAsync(int id, CambiarEstadoUsuarioDto request, int? adminId, CancellationToken ct = default);
        Task<Respuesta<UsuarioAdminDto>> CambiarRolAsync(int id, CambiarRolUsuarioDto request, int? adminId, CancellationToken ct = default);
        Task<Respuesta<bool>> RestablecerPasswordAsync(int id, RestablecerPasswordDto request, int? adminId, CancellationToken ct = default);

        // Listado paginado de la bitácora de auditoría (solo administradores)
        Task<Respuesta<Paginado<AuditoriaDto>>> ListarAuditoriaAsync(FiltroAuditoriaDto filtro, CancellationToken ct = default);
    }
}