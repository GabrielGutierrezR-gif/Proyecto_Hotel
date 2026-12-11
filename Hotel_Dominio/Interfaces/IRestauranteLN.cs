using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;

namespace Hotel_Dominio.Interfaces
{
    public interface IRestauranteLN
    {
        // ---------- Menú ----------
        Task<Respuesta<List<CategoriaMenuDto>>> ObtenerMenuAsync(bool soloDisponibles);
        Task<Respuesta<PlatilloDto>> ObtenerPlatilloAsync(int id);
        Task<Respuesta<PlatilloDto>> CrearPlatilloAsync(GuardarPlatilloDto request, int? usuarioId);
        Task<Respuesta<PlatilloDto>> EditarPlatilloAsync(int id, GuardarPlatilloDto request, int? usuarioId);
        Task<Respuesta<PlatilloDto>> CambiarDisponibilidadAsync(int id, bool disponible, int? usuarioId);
        Task<Respuesta<CategoriaMenuDto>> CrearCategoriaAsync(GuardarCategoriaDto request);
        Task<Respuesta<CategoriaMenuDto>> EditarCategoriaAsync(int id, GuardarCategoriaDto request);

        // ---------- Pedidos ----------
        Task<Respuesta<PedidoDto>> CrearPedidoAsync(CrearPedidoDto request, UsuarioActualDto usuario);
        Task<Respuesta<PedidoDto>> CambiarEstadoAsync(int pedidoId, CambiarEstadoPedidoDto request, UsuarioActualDto usuario, bool esCocina);
        Task<Respuesta<PedidoDto>> ObtenerPedidoAsync(int pedidoId, UsuarioActualDto usuario);
        Task<Respuesta<Paginado<PedidoDto>>> ListarPedidosAsync(FiltroPedidosDto filtro, CancellationToken ct = default);
        Task<Respuesta<List<PedidoDto>>> ListarMisPedidosAsync(UsuarioActualDto usuario);
        Task<Respuesta<List<PedidoDto>>> ColaCocinaAsync();
    }
}
