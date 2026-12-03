using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Supervisor,Recepcionista,Cajero")]
    public class ClientesController : ControladorBase
    {
        private readonly IClienteLN _clienteLN;

        public ClientesController(IClienteLN clienteLN)
        {
            _clienteLN = clienteLN;
        }

        // GET api/Clientes?buscar=perez&tipoClienteId=1&soloActivos=true
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] FiltroClientesDto filtro)
        {
            return Ok(await _clienteLN.ListarAsync(filtro));
        }

        // GET api/Clientes/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id)
        {
            var resultado = await _clienteLN.ObtenerPorIdAsync(id);
            return Responder(resultado);
        }

        // GET api/Clientes/documento?tipoDocumentoId=1&numero=112345678
        [HttpGet("documento")]
        public async Task<IActionResult> BuscarPorDocumento([FromQuery] int tipoDocumentoId, [FromQuery] string numero)
        {
            var resultado = await _clienteLN.BuscarPorDocumentoAsync(tipoDocumentoId, numero);
            return Responder(resultado);
        }

        // GET api/Clientes/tipos-documento
        [AllowAnonymous]
        [HttpGet("tipos-documento")]
        public async Task<IActionResult> TiposDocumento()
        {
            return Ok(await _clienteLN.ListarTiposDocumentoAsync());
        }

        // GET api/Clientes/tipos-cliente
        [AllowAnonymous]
        [HttpGet("tipos-cliente")]
        public async Task<IActionResult> TiposCliente()
        {
            return Ok(await _clienteLN.ListarTiposClienteAsync());
        }

        // POST api/Clientes
        [HttpPost]
        public async Task<IActionResult> Crear([FromBody] GuardarClienteDto request)
        {
            var resultado = await _clienteLN.CrearAsync(request);
            if (!resultado.Exito)
                return Responder(resultado);

            return CreatedAtAction(nameof(ObtenerPorId), new { id = resultado.Datos!.Id }, resultado);
        }

        // PUT api/Clientes/5
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Editar(int id, [FromBody] GuardarClienteDto request)
        {
            var resultado = await _clienteLN.EditarAsync(id, request);
            return Responder(resultado);
        }

        // PATCH api/Clientes/5/vincular-usuario/12   -> asocia el cliente con la cuenta de la app móvil
        [Authorize(Roles = "Admin,Recepcionista,Supervisor")]
        [HttpPatch("{id:int}/vincular-usuario/{usuarioId:int}")]
        public async Task<IActionResult> VincularUsuario(int id, int usuarioId)
        {
            return Responder(await _clienteLN.VincularUsuarioAsync(id, usuarioId, UsuarioId));
        }

        // DELETE api/Clientes/5   (borrado lógico: Activo = false)
        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Desactivar(int id)
        {
            var resultado = await _clienteLN.DesactivarAsync(id);
            return Responder(resultado);
        }
    }
}
