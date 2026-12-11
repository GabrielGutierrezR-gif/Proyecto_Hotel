using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    public class FiltroUsuariosDto
    {
        public string? Rol { get; set; }
        public bool? Activo { get; set; }
        public string? Busqueda { get; set; }
    }

    public class UsuarioAdminDto
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public DateTime FechaCreacionUtc { get; set; }
        public int? ClienteId { get; set; }
        public List<string> Roles { get; set; } = new();
    }

    public class CambiarEstadoUsuarioDto
    {
        [Required]
        public bool Activo { get; set; }

        [MaxLength(300)]
        public string? Motivo { get; set; }
    }

    public class CambiarRolUsuarioDto
    {
        [Required(ErrorMessage = "El nombre del rol es obligatorio.")]
        [MaxLength(50)]
        public string Rol { get; set; } = string.Empty;
    }

    public class RestablecerPasswordDto
    {
        [Required(ErrorMessage = "La nueva contraseña es requerida.")]
        [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
        [MaxLength(100)]
        public string NuevaPassword { get; set; } = string.Empty;
    }
}