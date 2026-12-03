using System.Security.Claims;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReservacionesController : ControllerBase
    {
        // Roles del personal del hotel (pueden ver y manejar reservaciones de cualquier cliente)
        private static readonly string[] RolesPersonal = { "Admin", "Supervisor", "Recepcionista", "Cajero", "Auditor" };

        private readonly IReservacionLN _reservacionLN;

        public ReservacionesController(IReservacionLN reservacionLN)
        {
            _reservacionLN = reservacionLN;
        }

        // POST api/Reservaciones/cotizar   -> calcula el precio sin guardar
        [HttpPost("cotizar")]
        public async Task<IActionResult> Cotizar([FromBody] ReservacionRequestDto request)
        {
            var resultado = await _reservacionLN.CotizarAsync(request, UsuarioActual());
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // POST api/Reservaciones
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Huesped")]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] ReservacionRequestDto request)
        {
            var resultado = await _reservacionLN.CrearAsync(request, UsuarioActual());
            if (!resultado.Exito)
                return BadRequest(resultado);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Datos!.Id }, resultado);
        }

        // GET api/Reservaciones?codigoEstado=Confirmada&desde=2026-12-01&hasta=2026-12-31&clienteId=3
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Cajero,Auditor")]
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] FiltroReservacionesDto filtro)
        {
            return Ok(await _reservacionLN.ListarAsync(filtro));
        }

        // GET api/Reservaciones/mias   -> reservaciones del huésped que inició sesión
        [HttpGet("mias")]
        public async Task<IActionResult> Mias()
        {
            var resultado = await _reservacionLN.ListarMiasAsync(UsuarioActual());
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // GET api/Reservaciones/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var resultado = await _reservacionLN.ObtenerPorIdAsync(id, UsuarioActual());
            return resultado.Exito ? Ok(resultado) : NotFound(resultado);
        }

        // GET api/Reservaciones/codigo/RES-261202-K7QM
        [HttpGet("codigo/{codigo}")]
        public async Task<IActionResult> ObtenerPorCodigo(string codigo)
        {
            var resultado = await _reservacionLN.ObtenerPorCodigoAsync(codigo, UsuarioActual());
            return resultado.Exito ? Ok(resultado) : NotFound(resultado);
        }

        // PATCH api/Reservaciones/5/confirmar   body: { "motivo": "Pagó anticipo en efectivo" }
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Cajero")]
        [HttpPatch("{id:int}/confirmar")]
        public async Task<IActionResult> Confirmar(int id, [FromBody] CambioEstadoReservacionDto request)
        {
            var resultado = await _reservacionLN.ConfirmarAsync(id, request, UsuarioActual());
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // PATCH api/Reservaciones/5/cancelar   body: { "motivo": "El cliente cambió de planes" }
        [HttpPatch("{id:int}/cancelar")]
        public async Task<IActionResult> Cancelar(int id, [FromBody] CancelarReservacionDto request)
        {
            var resultado = await _reservacionLN.CancelarAsync(id, request, UsuarioActual());
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        private UsuarioActualDto UsuarioActual()
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return new UsuarioActualDto
            {
                UsuarioId = int.TryParse(valor, out var id) ? id : null,
                EsPersonal = RolesPersonal.Any(User.IsInRole)
            };
        }
    }
}
