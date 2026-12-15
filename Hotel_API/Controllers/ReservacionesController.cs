using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReservacionesController : ControladorBase
    {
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
            return Responder(resultado);
        }

        // POST api/Reservaciones
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Huesped")]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] ReservacionRequestDto request)
        {
            var resultado = await _reservacionLN.CrearAsync(request, UsuarioActual());
            if (!resultado.Exito)
                return Responder(resultado);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Datos!.Id }, resultado);
        }

// GET api/Reservaciones?codigoEstado=Confirmada&desde=2026-12-01&hasta=2026-12-31&clienteId=3&pagina=1&tamanoPagina=20
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Cajero,Auditor")]
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] FiltroReservacionesDto filtro, CancellationToken ct)
        {
            return Responder(await _reservacionLN.ListarAsync(filtro, ct));
        }

        // GET api/Reservaciones/mias   -> reservaciones del huésped que inició sesión
        [HttpGet("mias")]
        public async Task<IActionResult> Mias(CancellationToken ct)
        {
            var resultado = await _reservacionLN.ListarMiasAsync(UsuarioActual(), ct);
            return Responder(resultado);
        }

        // GET api/Reservaciones/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id, CancellationToken ct)
        {
            var resultado = await _reservacionLN.ObtenerPorIdAsync(id, UsuarioActual(), ct);
            return Responder(resultado);
        }

        // PUT api/Reservaciones/5   body: { "fechaInicio": "...", "fechaFin": "...", "habitaciones": [...] }
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Huesped")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarReservacionDto request, CancellationToken ct)
        {
            return Responder(await _reservacionLN.ActualizarAsync(id, request, UsuarioActual(), ct));
        }

        // GET api/Reservaciones/codigo/RES-261202-K7QM
        [HttpGet("codigo/{codigo}")]
        public async Task<IActionResult> ObtenerPorCodigo(string codigo, CancellationToken ct)
        {
            var resultado = await _reservacionLN.ObtenerPorCodigoAsync(codigo, UsuarioActual(), ct);
            return Responder(resultado);
        }
        // PATCH api/Reservaciones/5/confirmar   body: { "motivo": "Pagó anticipo en efectivo" }
        [Authorize(Policy = "Reservaciones.Confirmar")]
        [HttpPatch("{id:int}/confirmar")]
        public async Task<IActionResult> Confirmar(int id, [FromBody] CambioEstadoReservacionDto request)
        {
            var resultado = await _reservacionLN.ConfirmarAsync(id, request, UsuarioActual());
            return Responder(resultado);
        }

        // PATCH api/Reservaciones/5/cancelar   body: { "motivo": "El cliente cambió de planes" }
        [HttpPatch("{id:int}/cancelar")]
        public async Task<IActionResult> Cancelar(int id, [FromBody] CancelarReservacionDto request)
        {
            var resultado = await _reservacionLN.CancelarAsync(id, request, UsuarioActual());
            return Responder(resultado);
        }
    }
}