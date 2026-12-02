using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TiposHabitacionController : ControllerBase
    {
        private readonly ITipoHabitacionLN _tipoHabitacionLN;

        public TiposHabitacionController(ITipoHabitacionLN tipoHabitacionLN)
        {
            _tipoHabitacionLN = tipoHabitacionLN;
        }

        // GET api/TiposHabitacion?soloActivos=true
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] bool soloActivos = true)
        {
            return Ok(await _tipoHabitacionLN.ListarAsync(soloActivos));
        }

        // GET api/TiposHabitacion/2
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var resultado = await _tipoHabitacionLN.ObtenerPorIdAsync(id);
            return resultado.Exito ? Ok(resultado) : NotFound(resultado);
        }

        // POST api/TiposHabitacion
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] GuardarTipoHabitacionDto request)
        {
            var resultado = await _tipoHabitacionLN.CrearAsync(request);
            if (!resultado.Exito)
                return BadRequest(resultado);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Datos!.Id }, resultado);
        }

        // PUT api/TiposHabitacion/2
        [Authorize(Roles = "Admin,Supervisor")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Editar(int id, [FromBody] GuardarTipoHabitacionDto request)
        {
            var resultado = await _tipoHabitacionLN.EditarAsync(id, request);
            return resultado.Exito ? Ok(resultado) : BadRequest(resultado);
        }
    }
}
