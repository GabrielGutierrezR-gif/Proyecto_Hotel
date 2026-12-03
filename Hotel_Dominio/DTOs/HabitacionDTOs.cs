using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== RESPUESTAS =====================

    public class HabitacionDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
        public int Piso { get; set; }
        public int TipoHabitacionId { get; set; }
        public string TipoHabitacion { get; set; } = string.Empty;
        public int CapacidadMaximaAdultos { get; set; }
        public int CapacidadMaximaNinos { get; set; }
        public int EstadoId { get; set; }
        public string EstadoCodigo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public decimal PrecioPorNoche { get; set; }
        public string? ImagenUrl { get; set; }
        public bool Activo { get; set; }
        public List<CamaHabitacionDto> Camas { get; set; } = new();
        public List<AmenidadDto> Amenidades { get; set; } = new();
    }

    public class CamaHabitacionDto
    {
        public int TipoCamaId { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public int Cantidad { get; set; }
    }

    public class AmenidadDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
    }

    public class EstadoHabitacionDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
    }

    public class HistorialEstadoHabitacionDto
    {
        public string EstadoAnterior { get; set; } = string.Empty;
        public string EstadoNuevo { get; set; } = string.Empty;
        public string? Usuario { get; set; }
        public string? Motivo { get; set; }
        public DateTime FechaUtc { get; set; }
    }

    // ===================== PETICIONES =====================

    public class CamaRequestDto
    {
        [Required] public int TipoCamaId { get; set; }
        [Range(1, 10)] public int Cantidad { get; set; } = 1;
    }

    public class CrearHabitacionDto
    {
        [Required, MaxLength(10)] public string Numero { get; set; } = string.Empty;
        [Range(0, 200)] public int Piso { get; set; }
        [Required] public int TipoHabitacionId { get; set; }

        // Si no se envía, se usa el precio base del tipo de habitación
        [Range(0.01, 1000000)] public decimal? PrecioPorNoche { get; set; }

        [MaxLength(400)] public string? ImagenUrl { get; set; }
        public List<CamaRequestDto> Camas { get; set; } = new();
        public List<int> AmenidadIds { get; set; } = new();
    }

    public class EditarHabitacionDto
    {
        [Required, MaxLength(10)] public string Numero { get; set; } = string.Empty;
        [Range(0, 200)] public int Piso { get; set; }
        [Required] public int TipoHabitacionId { get; set; }
        [Range(0.01, 1000000)] public decimal PrecioPorNoche { get; set; }
        [MaxLength(400)] public string? ImagenUrl { get; set; }
        public bool Activo { get; set; } = true;
        public List<CamaRequestDto> Camas { get; set; } = new();
        public List<int> AmenidadIds { get; set; } = new();
    }

    public class CambiarEstadoHabitacionDto
    {
        // Disponible, Reservada, Ocupada, EnLimpieza, EnMantenimiento, Bloqueada
        [Required] public string CodigoEstado { get; set; } = string.Empty;
        [MaxLength(300)] public string? Motivo { get; set; }
    }

    public class FiltroHabitacionesDto
    {
        public int? TipoHabitacionId { get; set; }
        public string? CodigoEstado { get; set; }
        public int? Piso { get; set; }
        public bool SoloActivas { get; set; } = true;
    }

    public class FiltroDisponibilidadDto
    {
        [Required] public DateOnly FechaInicio { get; set; }
        [Required] public DateOnly FechaFin { get; set; }
        [Range(1, 20)] public int Adultos { get; set; } = 1;
        [Range(0, 20)] public int Ninos { get; set; } = 0;
        public int? TipoHabitacionId { get; set; }

        // Debe tener TODAS estas amenidades (ej. ?amenidadIds=3&amenidadIds=5)
        public List<int> AmenidadIds { get; set; } = new();
        public decimal? PrecioMinimo { get; set; }
        public decimal? PrecioMaximo { get; set; }

        // precio (por defecto), precio_desc, capacidad
        public string? OrdenarPor { get; set; }
    }

    // ===================== TIPOS DE HABITACIÓN =====================

    public class TipoHabitacionDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public int CapacidadBaseAdultos { get; set; }
        public int CapacidadMaximaAdultos { get; set; }
        public int CapacidadMaximaNinos { get; set; }
        public decimal PrecioBasePorNoche { get; set; }
        public decimal CargoPersonaAdicional { get; set; }
        public bool Activo { get; set; }
        public int CantidadHabitaciones { get; set; }
    }

    public class GuardarTipoHabitacionDto
    {
        [Required, MaxLength(50)] public string Nombre { get; set; } = string.Empty;
        [MaxLength(500)] public string? Descripcion { get; set; }
        [Range(1, 20)] public int CapacidadBaseAdultos { get; set; } = 1;
        [Range(1, 20)] public int CapacidadMaximaAdultos { get; set; } = 1;
        [Range(0, 20)] public int CapacidadMaximaNinos { get; set; } = 0;
        [Range(0.01, 1000000)] public decimal PrecioBasePorNoche { get; set; }
        [Range(0, 1000000)] public decimal CargoPersonaAdicional { get; set; } = 0;
        public bool Activo { get; set; } = true;
    }
}
