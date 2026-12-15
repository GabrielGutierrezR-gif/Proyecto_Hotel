using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PagosController : ControladorBase
    {
        private readonly IPagoLN _pagoLN;

        public PagosController(IPagoLN pagoLN)
        {
            _pagoLN = pagoLN;
        }

        // POST api/Pagos
        // body: { "reservacionId": 1, "monto": 130.94, "metodoPago": "Tarjeta", "referencia": "AUT-55821", "ultimosCuatro": "4242" }
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Cajero,Huesped")]
        [HttpPost]
        public async Task<IActionResult> Registrar([FromBody] RegistrarPagoDto request)
        {
            var resultado = await _pagoLN.RegistrarAsync(request, UsuarioActual());
            return Responder(resultado, StatusCodes.Status201Created);
        }

        // POST api/Pagos/5/reverso   body: { "motivo": "Cobro duplicado" }
        [Authorize(Policy = "Pagos.Reversar")]
        [HttpPost("{id:int}/reverso")]
        public async Task<IActionResult> Reversar(int id, [FromBody] ReversarPagoDto request)
        {
            var resultado = await _pagoLN.ReversarAsync(id, request, UsuarioActual());
            return Responder(resultado, StatusCodes.Status201Created);
        }

        // GET api/Pagos/reservacion/1   -> pagos + estado de cuenta (el huésped solo ve los suyos)
        [HttpGet("reservacion/{reservacionId:int}")]
        public async Task<IActionResult> PorReservacion(int reservacionId)
        {
            return Responder(await _pagoLN.ListarPorReservacionAsync(reservacionId, UsuarioActual()));
        }

        // GET api/Pagos/estado-cuenta/1
        [HttpGet("estado-cuenta/{reservacionId:int}")]
        public async Task<IActionResult> EstadoCuenta(int reservacionId)
        {
            return Responder(await _pagoLN.EstadoCuentaAsync(reservacionId, UsuarioActual()));
        }
    }
}