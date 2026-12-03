using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    // Perfil del usuario que inició sesión. El Id sale del token, nunca del body ni de la URL,
    // así un huésped no puede ver ni modificar el perfil de otro.
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PerfilController : ControladorBase
    {
        private readonly IClienteLN _clienteLN;

        public PerfilController(IClienteLN clienteLN)
        {
            _clienteLN = clienteLN;
        }

        // GET api/Perfil
        [HttpGet]
        public async Task<IActionResult> Obtener()
        {
            if (UsuarioId == null) return Unauthorized();
            return Responder(await _clienteLN.ObtenerPerfilAsync(UsuarioId.Value));
        }

        // PUT api/Perfil/cliente   -> crea (la primera vez) o actualiza los datos de cliente del huésped
        [Authorize(Roles = "Huesped")]
        [HttpPut("cliente")]
        public async Task<IActionResult> GuardarCliente([FromBody] GuardarClienteDto request)
        {
            if (UsuarioId == null) return Unauthorized();
            return Responder(await _clienteLN.GuardarMiClienteAsync(UsuarioId.Value, request));
        }
    }
}
