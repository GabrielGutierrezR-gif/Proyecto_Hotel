using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== PETICIONES =====================

    public class HuespedRequestDto
    {
        [Required] public int TipoDocumentoId { get; set; }
        [Required, MaxLength(30)] public string NumeroDocumento { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Nombres { get; set; } = string.Empty;
        [Required, MaxLength(100)] public string Apellidos { get; set; } = string.Empty;
        [Required] public DateOnly FechaNacimiento { get; set; }
    }

    public class HabitacionReservaRequestDto
    {
        [Required] public int HabitacionId { get; set; }

        // Personas que dormirán en esta habitación (además del titular, si TitularSeHospeda = true)
        public List<HuespedRequestDto> Huespedes { get; set; } = new();
    }

    public class ReservacionRequestDto
    {
        // Lo usa el personal del hotel. Si quien reserva es un Huésped, se toma su propio cliente.
        public int? ClienteId { get; set; }

        [Required] public DateOnly FechaInicio { get; set; }
        [Required] public DateOnly FechaFin { get; set; }

        // true = el cliente titular se hospeda en la primera habitación (no hay que repetirlo en Huespedes)
        public bool TitularSeHospeda { get; set; } = true;

        [MaxLength(30)] public string? CodigoDescuento { get; set; }
        [MaxLength(500)] public string? Observaciones { get; set; }

        [MinLength(1)] public List<HabitacionReservaRequestDto> Habitaciones { get; set; } = new();
    }

    public class CambioEstadoReservacionDto
    {
        [MaxLength(300)] public string? Motivo { get; set; }
    }

    public class CancelarReservacionDto
    {
        [Required, MaxLength(300)] public string Motivo { get; set; } = string.Empty;
    }

    public class ActualizarReservacionDto
    {
        [Required] public DateOnly FechaInicio { get; set; }

        [Required] public DateOnly FechaFin { get; set; }

        [MaxLength(30)] public string? CodigoDescuento { get; set; }

        [MaxLength(500)] public string? Observaciones { get; set; }

        [MinLength(1)] public List<HabitacionReservaRequestDto> Habitaciones { get; set; } = new();
    }

    public class FiltroReservacionesDto
    {
        public string? Codigo { get; set; }
        public int? ClienteId { get; set; }
        // PendientePago, Confirmada, EnCurso, Completada, Cancelada
        public string? CodigoEstado { get; set; }
        // Reservaciones que se cruzan con este rango de fechas
        public DateOnly? Desde { get; set; }
        public DateOnly? Hasta { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
    }
    // ===================== RESPUESTAS =====================

    public class CotizacionDto
    {
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public int Noches { get; set; }
        public int CantidadAdultos { get; set; }
        public int CantidadNinos { get; set; }
        public string? Temporada { get; set; }
        public string TipoCliente { get; set; } = string.Empty;
        public string? Descuento { get; set; }
        public string Impuesto { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal DescuentoTipoCliente { get; set; }
        public decimal DescuentoCodigo { get; set; }
        public decimal MontoDescuento { get; set; }
        public decimal MontoImpuestos { get; set; }
        public decimal Total { get; set; }
        public decimal AnticipoRequerido { get; set; }
        public List<HabitacionCotizadaDto> Habitaciones { get; set; } = new();
    }

    public class HabitacionCotizadaDto
    {
        public int HabitacionId { get; set; }
        public string Numero { get; set; } = string.Empty;
        public string TipoHabitacion { get; set; } = string.Empty;
        public decimal TarifaBaseHabitacion { get; set; }
        public decimal AjusteTemporada { get; set; }
        public decimal CargoHuespedesAdicionales { get; set; }
        public decimal TarifaFinalNoche { get; set; }
        public decimal TotalEstadia { get; set; }
        public List<HuespedCotizadoDto> Huespedes { get; set; } = new();
    }

    public class HuespedCotizadoDto
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public string NumeroDocumento { get; set; } = string.Empty;
        public int Edad { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public decimal TarifaAplicadaHuesped { get; set; }
    }

    public class ReservacionResumenDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public int ClienteId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public int CantidadAdultos { get; set; }
        public int CantidadNinos { get; set; }
        public List<string> Habitaciones { get; set; } = new();
        public string EstadoCodigo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public DateTime FechaCreacionUtc { get; set; }
    }

    public class ReservacionDetalleDto : ReservacionResumenDto
    {
        public string TipoCliente { get; set; } = string.Empty;
        public string? Temporada { get; set; }
        public string? Descuento { get; set; }
        public string Impuesto { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal MontoDescuento { get; set; }
        public decimal MontoImpuestos { get; set; }
        public decimal AnticipoRequerido { get; set; }
        public string? Observaciones { get; set; }
        public string? MotivoCancelacion { get; set; }
        public List<HabitacionCotizadaDto> DetalleHabitaciones { get; set; } = new();
        public List<HistorialReservacionDto> Historial { get; set; } = new();
    }

    public class HistorialReservacionDto
    {
        public string? EstadoAnterior { get; set; }
        public string EstadoNuevo { get; set; } = string.Empty;
        public string? Usuario { get; set; }
        public string? Motivo { get; set; }
        public DateTime FechaUtc { get; set; }
    }

    // Quién hace la petición (lo arma el controlador a partir del token)
    public class UsuarioActualDto
    {
        public int? UsuarioId { get; set; }
        public bool EsPersonal { get; set; }
    }
}
