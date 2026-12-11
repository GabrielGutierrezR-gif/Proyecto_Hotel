using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PedidosController : ControladorBase
    {
        private readonly IRestauranteLN _restauranteLN;

        public PedidosController(IRestauranteLN restauranteLN)
        {
            _restauranteLN = restauranteLN;
        }

        private bool EsCocina => User.IsInRole("PersonalCocina");

        // En pedidos la cocina también cuenta como personal (puede ver pedidos de cualquier cliente)
        private UsuarioActualDto UsuarioPedidos()
        {
            var u = UsuarioActual();
            u.EsPersonal = u.EsPersonal || EsCocina;
            return u;
        }

        // POST api/Pedidos
        // Huésped: { "modalidad": "RoomService", "habitacionId": 3, "items": [ { "platilloId": 1, "cantidad": 2 } ] }
        // Personal: igual, más "clienteId"
        [Authorize(Roles = "Huesped,Admin,Supervisor,Recepcionista")]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearPedidoDto request)
        {
            return Responder(await _restauranteLN.CrearPedidoAsync(request, UsuarioActual()), StatusCodes.Status201Created);
        }

        // PATCH api/Pedidos/5/estado   body: { "codigoEstado": "EnPreparacion" }
        [HttpPatch("{id:int}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] CambiarEstadoPedidoDto request)
        {
            return Responder(await _restauranteLN.CambiarEstadoAsync(id, request, UsuarioActual(), EsCocina));
        }

        // GET api/Pedidos/cocina   -> pantalla de cocina (pedidos activos en orden)
        [Authorize(Roles = "PersonalCocina,Admin,Supervisor,Recepcionista")]
        [HttpGet("cocina")]
        public async Task<IActionResult> Cocina()
        {
            return Responder(await _restauranteLN.ColaCocinaAsync());
        }

        // GET api/Pedidos?codigoEstado=Entregado&modalidad=RoomService&desde=2026-12-01&hasta=2026-12-31&pagina=1&tamanoPagina=20
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Cajero,Auditor,PersonalCocina")]
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] FiltroPedidosDto filtro, CancellationToken ct)
        {
            return Responder(await _restauranteLN.ListarPedidosAsync(filtro, ct));
        }

        // GET api/Pedidos/mios   -> pedidos del huésped que inició sesión
        [HttpGet("mios")]
        public async Task<IActionResult> Mios()
        {
            return Responder(await _restauranteLN.ListarMisPedidosAsync(UsuarioActual()));
        }

        // GET api/Pedidos/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Obtener(int id)
        {
            return Responder(await _restauranteLN.ObtenerPedidoAsync(id, UsuarioPedidos()));
        }
    }
}
