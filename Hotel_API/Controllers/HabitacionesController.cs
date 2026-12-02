using System.Security.Claims;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HabitacionesController : ControllerBase
    {
        private readonly IHabitacionLN _habitacionLN;

        public HabitacionesController(IHabitacionLN habitacionLN)
        {
            _habitacionLN = habitacionLN;
        }

        // GET api/Habitaciones?tipoHabitacionId=2&codigoEstado=Disponible&piso=1&soloActivas=true
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] FiltroHabitacionesDto filtro)
        {
            var resultado = await _habitacionLN.ListarAsync(filtro);
            return Ok(resultado);
        }

        // GET api/Habitaciones/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var resultado = await _habitacionLN.ObtenerPorIdAsync(id);
            return resultado.Exito ? Ok(resultado) : NotFound(resultado);
        }

        // GET api/Habitaciones/disponibles?fechaInicio=2026-12-20&fechaFin=2026-12-23&adultos=2&ninos=1
        [HttpGet("disponibles")]
        public async Task<IActionResult> Disponibles([FromQuery] FiltroDisponibilidadDto filtro)
        {
            var resultado = await _habitacionLN.ListarDisponiblesAsync(filtro);
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // GET api/Habitaciones/estados
        [HttpGet("estados")]
        public async Task<IActionResult> Estados()
        {
            return Ok(await _habitacionLN.ListarEstadosAsync());
        }

        // GET api/Habitaciones/amenidades
        [HttpGet("amenidades")]
        public async Task<IActionResult> Amenidades()
        {
            return Ok(await _habitacionLN.ListarAmenidadesAsync());
        }

        // GET api/Habitaciones/5/historial
        [Authorize(Roles = "Admin,Supervisor,Recepcionista,Auditor")]
        [HttpGet("{id:int}/historial")]
        public async Task<IActionResult> Historial(int id)
        {
            var resultado = await _habitacionLN.ObtenerHistorialAsync(id);
            return resultado.Exito ? Ok(resultado) : NotFound(resultado);
        }

        // POST api/Habitaciones
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] CrearHabitacionDto request)
        {
            var resultado = await _habitacionLN.CrearAsync(request);
            if (!resultado.Exito)
                return BadRequest(resultado);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Datos!.Id }, resultado);
        }

        // PUT api/Habitaciones/5
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Editar(int id, [FromBody] EditarHabitacionDto request)
        {
            var resultado = await _habitacionLN.EditarAsync(id, request);
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // PATCH api/Habitaciones/5/estado   body: { "codigoEstado": "EnLimpieza", "motivo": "Check-out" }
        [Authorize(Roles = "Admin,Supervisor,Recepcionista")]
        [HttpPatch("{id:int}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] CambiarEstadoHabitacionDto request)
        {
            var resultado = await _habitacionLN.CambiarEstadoAsync(id, request, ObtenerUsuarioId());
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // DELETE api/Habitaciones/5   (borrado lógico: Activo = false)
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Desactivar(int id)
        {
            var resultado = await _habitacionLN.DesactivarAsync(id);
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }

        // El token guarda el Id del usuario en el claim "sub"
        private int? ObtenerUsuarioId()
        {
            var valor = User.FindFirstValue(ClaimTypes.NameIdentifier)
                        ?? User.FindFirstValue("sub");
            return int.TryParse(valor, out var id) ? id : null;
        }
    }
}
