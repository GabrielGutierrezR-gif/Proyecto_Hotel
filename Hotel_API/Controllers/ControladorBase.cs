using System.Security.Claims;
using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    // Base para los controladores: convierte Respuesta<T> al código HTTP correcto
    // y obtiene el usuario actual desde los claims del token (nunca desde el body).
    public abstract class ControladorBase : ControllerBase
    {
        protected static readonly string[] RolesPersonal = { "Admin", "Supervisor", "Recepcionista", "Cajero", "Auditor" };

        protected IActionResult Responder<T>(Respuesta<T> resultado, int codigoExito = StatusCodes.Status200OK)
        {
            if (resultado.Exito)
                return StatusCode(codigoExito, resultado);

            var codigo = resultado.TipoError == TipoError.Ninguno
                ? StatusCodes.Status400BadRequest
                : (int)resultado.TipoError;

            return StatusCode(codigo, resultado);
        }

        protected int? UsuarioId
        {
            get
            {
                var valor = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
                return int.TryParse(valor, out var id) ? id : null;
            }
        }

        protected UsuarioActualDto UsuarioActual() => new()
        {
            UsuarioId = UsuarioId,
            EsPersonal = RolesPersonal.Any(User.IsInRole)
        };
    }
}
