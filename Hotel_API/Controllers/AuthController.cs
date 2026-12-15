using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControladorBase
    {
        private readonly IAuthLN _authLN;

        public AuthController(IAuthLN authLN)
        {
            _authLN = authLN;
        }

        // Registro público (app de huéspedes): siempre crea rol Huesped
        [AllowAnonymous]
        [HttpPost("registro")]
        public async Task<IActionResult> Registro([FromBody] RegistroRequestDto request)
        {
            var resultado = await _authLN.RegistrarAsync(request);
            return Responder(resultado, StatusCodes.Status201Created);
        }

        // Registro de personal (Recepcionista, Cajero, Supervisor, Admin...): requiere permiso Usuarios.Administrar
        [Authorize(Policy = "Usuarios.Administrar")]
        [HttpPost("registro-personal")]
        public async Task<IActionResult> RegistroPersonal([FromBody] RegistroRequestDto request)
        {
            var resultado = await _authLN.RegistrarPersonalAsync(request, UsuarioId);
            return Responder(resultado, StatusCodes.Status201Created);
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
        {
            var resultado = await _authLN.LoginAsync(request);
            return resultado.Exito ? Ok(resultado) : Unauthorized(resultado);
        }

        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequestDto request)
        {
            var resultado = await _authLN.RefrescarTokenAsync(request.RefreshToken);
            return resultado.Exito ? Ok(resultado) : Unauthorized(resultado);
        }

        // Cierre de sesión: revoca el refresh token (o todos, con "todasLasSesiones": true)
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequestDto request)
        {
            var resultado = await _authLN.LogoutAsync(request.RefreshToken, UsuarioId, request.TodasLasSesiones);
            return Responder(resultado);
        }

        [Authorize]
        [HttpGet("perfil")]
        public IActionResult Perfil()
        {
            var claims = User.Claims.Select(c => new { c.Type, c.Value }).ToList();
            return Responder(Respuesta<object>.Ok(claims, "Token válido"));
        }
    }
}