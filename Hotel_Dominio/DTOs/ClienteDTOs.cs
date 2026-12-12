using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== RESPUESTAS =====================

    public class ClienteDto
    {
        public int Id { get; set; }
        public int TipoDocumentoId { get; set; }
        public string TipoDocumento { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public int TipoClienteId { get; set; }
        public string TipoCliente { get; set; } = string.Empty;
        public decimal PorcentajeDescuento { get; set; }
        public string Nombres { get; set; } = string.Empty;
        public string Apellidos { get; set; } = string.Empty;
        public string NombreCompleto => $"{Nombres} {Apellidos}";
        public string Nacionalidad { get; set; } = string.Empty;
        public DateOnly FechaNacimiento { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? Telefono { get; set; }
        public string? Preferencias { get; set; }
        public DateTime FechaRegistroUtc { get; set; }
        public bool Activo { get; set; }
        public int CantidadReservaciones { get; set; }
    }

    public class TipoDocumentoDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int LongitudMinima { get; set; }
        public int LongitudMaxima { get; set; }
    }

    public class TipoClienteDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal PorcentajeDescuentoDefault { get; set; }
    }

    // ===================== PETICIONES =====================

    public class GuardarClienteDto
    {
        [Required] public int TipoDocumentoId { get; set; }
        [Required, MaxLength(30)] public string NumeroDocumento { get; set; } = string.Empty;

        // Si no se envía, se usa "Regular"
        public int? TipoClienteId { get; set; }

        [Required, MaxLength(100)] public string Nombres { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Apellidos { get; set; } = string.Empty;
        [Required, MaxLength(60)] public string Nacionalidad { get; set; } = string.Empty;
        [Required] public DateOnly FechaNacimiento { get; set; }
        [Required, EmailAddress, MaxLength(150)] public string Email { get; set; } = string.Empty;
        [MaxLength(20)] public string? Telefono { get; set; }
        [MaxLength(500)] public string? Preferencias { get; set; }
        public bool Activo { get; set; } = true;
    }

    public class FiltroClientesDto
    {
        // Busca en nombres, apellidos, email y número de documento
        public string? Buscar { get; set; }
        public int? TipoClienteId { get; set; }
        public bool SoloActivos { get; set; } = true;
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
    }

    public class PerfilDto
    {
        public int UsuarioId { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();

        // null si todavía no completó sus datos de cliente
        public ClienteDto? Cliente { get; set; }
    }
}