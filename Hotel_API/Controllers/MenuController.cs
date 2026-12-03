using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MenuController : ControladorBase
    {
        private readonly IRestauranteLN _restauranteLN;

        public MenuController(IRestauranteLN restauranteLN)
        {
            _restauranteLN = restauranteLN;
        }

        // GET api/Menu   -> menú público por categorías (solo platillos disponibles)
        // GET api/Menu?todos=true  -> incluye agotados e inactivos (para administración)
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Menu([FromQuery] bool todos = false)
        {
            return Responder(await _restauranteLN.ObtenerMenuAsync(soloDisponibles: !todos));
        }

        // GET api/Menu/platillos/3
        [AllowAnonymous]
        [HttpGet("platillos/{id:int}")]
        public async Task<IActionResult> Platillo(int id)
        {
            return Responder(await _restauranteLN.ObtenerPlatilloAsync(id));
        }

        // POST api/Menu/platillos
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost("platillos")]
        public async Task<IActionResult> CrearPlatillo([FromBody] GuardarPlatilloDto request)
        {
            return Responder(await _restauranteLN.CrearPlatilloAsync(request, UsuarioId), StatusCodes.Status201Created);
        }

        // PUT api/Menu/platillos/3
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPut("platillos/{id:int}")]
        public async Task<IActionResult> EditarPlatillo(int id, [FromBody] GuardarPlatilloDto request)
        {
            return Responder(await _restauranteLN.EditarPlatilloAsync(id, request, UsuarioId));
        }

        // PATCH api/Menu/platillos/3/disponibilidad   body: { "disponible": false }   (la cocina marca agotados)
        [Authorize(Roles = "Admin,Supervisor,PersonalCocina")]
        [HttpPatch("platillos/{id:int}/disponibilidad")]
        public async Task<IActionResult> Disponibilidad(int id, [FromBody] DisponibilidadPlatilloDto request)
        {
            return Responder(await _restauranteLN.CambiarDisponibilidadAsync(id, request.Disponible, UsuarioId));
        }

        // POST api/Menu/categorias
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost("categorias")]
        public async Task<IActionResult> CrearCategoria([FromBody] GuardarCategoriaDto request)
        {
            return Responder(await _restauranteLN.CrearCategoriaAsync(request), StatusCodes.Status201Created);
        }

        // PUT api/Menu/categorias/2
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPut("categorias/{id:int}")]
        public async Task<IActionResult> EditarCategoria(int id, [FromBody] GuardarCategoriaDto request)
        {
            return Responder(await _restauranteLN.EditarCategoriaAsync(id, request));
        }
    }
}
