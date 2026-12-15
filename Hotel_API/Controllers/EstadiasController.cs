using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class EstadiasController : ControladorBase
    {
        private readonly IEstadiaLN _estadiaLN;

        public EstadiasController(IEstadiaLN estadiaLN)
        {
            _estadiaLN = estadiaLN;
        }

        private bool PuedeHacerAjustes =>
            User.HasClaim("permiso", "Estadias.Ajustes") || User.IsInRole("Admin") || User.IsInRole("Supervisor");

        // POST api/Estadias/checkin   body: { "reservacionId": 1, "identidadVerificada": true }
        [Authorize(Policy = "Estadias.CheckIn")]
        [HttpPost("checkin")]
        public async Task<IActionResult> CheckIn([FromBody] CheckInDto request)
        {
            return Responder(await _estadiaLN.CheckInAsync(request, UsuarioActual()), StatusCodes.Status201Created);
        }

        // GET api/Estadias/mias   -> estadías activas del huésped que inició sesión (id y número de habitación incluidos)
        [HttpGet("mias")]
        public async Task<IActionResult> Mias()
        {
            return Responder(await _estadiaLN.ListarMiasAsync(UsuarioActual()));
        }

        // GET api/Estadias/estado-cuenta/1   -> lo que falta pagar antes del check-out (incluye late check-out estimado)
        [HttpGet("estado-cuenta/{reservacionId:int}")]
        public async Task<IActionResult> EstadoCuenta(int reservacionId)
        {
            return Responder(await _estadiaLN.EstadoCuentaCheckOutAsync(reservacionId, UsuarioActual()));
        }

        // POST api/Estadias/checkout   body: { "reservacionId": 1, "cobrarLateCheckOut": true }
        [Authorize(Policy = "Estadias.CheckOut")]
        [HttpPost("checkout")]
        public async Task<IActionResult> CheckOut([FromBody] CheckOutDto request)
        {
            return Responder(await _estadiaLN.CheckOutAsync(request, UsuarioActual(), PuedeHacerAjustes));
        }

        // GET api/Estadias/activas   -> huéspedes que están en el hotel ahora
        [Authorize(Roles = "Admin,Recepcionista,Supervisor,Cajero,Auditor")]
        [HttpGet("activas")]
        public async Task<IActionResult> Activas()
        {
            return Responder(await _estadiaLN.ListarActivasAsync());
        }

        // GET api/Estadias/reservacion/1
        [HttpGet("reservacion/{reservacionId:int}")]
        public async Task<IActionResult> PorReservacion(int reservacionId)
        {
            return Responder(await _estadiaLN.ObtenerPorReservacionAsync(reservacionId, UsuarioActual()));
        }

        // POST api/Estadias/reservacion/1/cargos
        // body: { "tipo": "ServicioAdicional", "descripcion": "Lavandería", "subtotal": 15 }
        // body: { "tipo": "Ajuste", "descripcion": "Cortesía por ruido", "subtotal": -20, "justificacion": "Queja del huésped" }  (Supervisor/Admin)
        [Authorize(Roles = "Admin,Recepcionista,Supervisor,Cajero")]
        [HttpPost("reservacion/{reservacionId:int}/cargos")]
        public async Task<IActionResult> RegistrarCargo(int reservacionId, [FromBody] RegistrarCargoDto request)
        {
            return Responder(await _estadiaLN.RegistrarCargoAsync(reservacionId, request, UsuarioActual(), PuedeHacerAjustes),
                StatusCodes.Status201Created);
        }

        // GET api/Estadias/reservacion/1/cargos
        [HttpGet("reservacion/{reservacionId:int}/cargos")]
        public async Task<IActionResult> Cargos(int reservacionId)
        {
            return Responder(await _estadiaLN.ListarCargosAsync(reservacionId, UsuarioActual()));
        }
    }
}