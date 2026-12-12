using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "Usuarios.Administrar")]
    public class UsuariosController : ControladorBase
    {
        private readonly IUsuarioLN _usuarioLN;

        public UsuariosController(IUsuarioLN usuarioLN)
        {
            _usuarioLN = usuarioLN;
        }

        // GET api/Usuarios?rol=Cajero&activo=true&busqueda=carlos
        [HttpGet]
        public async Task<IActionResult> Listar([FromQuery] FiltroUsuariosDto filtro, CancellationToken ct)
        {
            return Responder(await _usuarioLN.ListarAsync(filtro, ct));
        }

        // GET api/Usuarios/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> ObtenerPorId(int id, CancellationToken ct)
        {
            return Responder(await _usuarioLN.ObtenerPorIdAsync(id, ct));
        }

        // PATCH api/Usuarios/5/estado   body: { "activo": false, "motivo": "Fin de contrato" }
        [HttpPatch("{id:int}/estado")]
        public async Task<IActionResult> CambiarEstado(int id, [FromBody] CambiarEstadoUsuarioDto request, CancellationToken ct)
        {
            return Responder(await _usuarioLN.CambiarEstadoAsync(id, request, UsuarioId, ct));
        }

        // PATCH api/Usuarios/5/rol   body: { "rol": "Supervisor" }
        [HttpPatch("{id:int}/rol")]
        public async Task<IActionResult> CambiarRol(int id, [FromBody] CambiarRolUsuarioDto request, CancellationToken ct)
        {
            return Responder(await _usuarioLN.CambiarRolAsync(id, request, UsuarioId, ct));
        }

        // PATCH api/Usuarios/5/password   body: { "nuevaPassword": "NuevaClave2026*" }
        [HttpPatch("{id:int}/password")]
        public async Task<IActionResult> RestablecerPassword(int id, [FromBody] RestablecerPasswordDto request, CancellationToken ct)
        {
            return Responder(await _usuarioLN.RestablecerPasswordAsync(id, request, UsuarioId, ct));
        }

        // GET api/Usuarios/auditoria?usuarioId=5&accion=CrearPedido&desde=2026-12-01&hasta=2026-12-31&pagina=1&tamanoPagina=20
        [HttpGet("auditoria")]
        public async Task<IActionResult> Auditoria([FromQuery] FiltroAuditoriaDto filtro, CancellationToken ct)
        {
            return Responder(await _usuarioLN.ListarAuditoriaAsync(filtro, ct));
        }
    }
}