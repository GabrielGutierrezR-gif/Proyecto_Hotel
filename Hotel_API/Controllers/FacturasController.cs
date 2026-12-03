using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FacturasController : ControladorBase
    {
        private readonly IEstadiaLN _estadiaLN;

        public FacturasController(IEstadiaLN estadiaLN)
        {
            _estadiaLN = estadiaLN;
        }

        // GET api/Facturas/3   (el huésped solo puede ver las suyas)
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            return Responder(await _estadiaLN.ObtenerFacturaAsync(id, UsuarioActual()));
        }

        // GET api/Facturas/reservacion/1
        [HttpGet("reservacion/{reservacionId:int}")]
        public async Task<IActionResult> PorReservacion(int reservacionId)
        {
            return Responder(await _estadiaLN.FacturasPorReservacionAsync(reservacionId, UsuarioActual()));
        }
    }
}
