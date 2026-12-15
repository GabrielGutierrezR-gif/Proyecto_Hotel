using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== PETICIONES =====================

    public class CheckInDto
    {
        [Required] public int ReservacionId { get; set; }

        // El recepcionista confirma que revisó el documento del titular y de los huéspedes
        public bool IdentidadVerificada { get; set; }

        [MaxLength(300)] public string? Observaciones { get; set; }
    }

    public class CheckOutDto
    {
        [Required] public int ReservacionId { get; set; }

        // Si se pone false, no se cobra la salida tardía (requiere rol Supervisor o Admin)
        public bool CobrarLateCheckOut { get; set; } = true;

        [MaxLength(300)] public string? Observaciones { get; set; }
    }

    public class RegistrarCargoDto
    {
        // ServicioAdicional o Ajuste (LateCheckOut lo calcula el sistema en el check-out)
        [Required, MaxLength(20)] public string Tipo { get; set; } = "ServicioAdicional";
        [Required, MaxLength(200)] public string Descripcion { get; set; } = string.Empty;

        // Monto sin impuesto. En un Ajuste puede ser negativo (rebaja autorizada).
        [Range(-100000000, 100000000)] public decimal Subtotal { get; set; }

        // Obligatoria para Ajuste
        [MaxLength(300)] public string? Justificacion { get; set; }
    }

    // ===================== RESPUESTAS =====================

    public class EstadiaDto
    {
        public int Id { get; set; }
        public int ReservacionId { get; set; }
        public string CodigoReservacion { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public int ClienteId { get; set; }
        public List<string> Habitaciones { get; set; } = new();
        // Id real + número de cada habitación de la estadía (para pedidos de room service)
        public List<HabitacionEstadiaDto> HabitacionesDetalle { get; set; } = new();
        // Saldo pendiente actual (hospedaje + cargos + restaurante + late check-out estimado - pagos). Nunca negativo.
        public decimal SaldoPendiente { get; set; }
        public DateOnly FechaSalidaPrevista { get; set; }
        public DateTime CheckInRealUtc { get; set; }
        public DateTime? CheckOutRealUtc { get; set; }
        public string UsuarioCheckIn { get; set; } = string.Empty;
        public string? UsuarioCheckOut { get; set; }
        public string? CodigoAcceso { get; set; }
        public string EstadoReservacion { get; set; } = string.Empty;
    }

    public class HabitacionEstadiaDto
    {
        public int Id { get; set; }
        public string Numero { get; set; } = string.Empty;
    }

    public class CargoDto
    {
        public int Id { get; set; }
        public string Tipo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal Subtotal { get; set; }
        public decimal MontoImpuesto { get; set; }
        public decimal Total { get; set; }
        public string? Justificacion { get; set; }
        public string Usuario { get; set; } = string.Empty;
        public DateTime FechaUtc { get; set; }
    }

    public class CheckOutResultadoDto
    {
        public EstadiaDto Estadia { get; set; } = new();
        public FacturaDto Factura { get; set; } = new();
    }

    public class FacturaDto
    {
        public int Id { get; set; }
        public string NumeroFactura { get; set; } = string.Empty;
        public int ReservacionId { get; set; }
        public string CodigoReservacion { get; set; } = string.Empty;
        public int ClienteId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string DocumentoCliente { get; set; } = string.Empty;
        public string EmailCliente { get; set; } = string.Empty;
        public string Impuesto { get; set; } = string.Empty;
        public string? Descuento { get; set; }
        public decimal Subtotal { get; set; }
        public decimal MontoDescuento { get; set; }
        public decimal MontoImpuestos { get; set; }
        public decimal Total { get; set; }
        public decimal TotalPagado { get; set; }
        public string EmitidaPor { get; set; } = string.Empty;
        public DateTime FechaEmisionUtc { get; set; }
        public List<DetalleFacturaDto> Detalle { get; set; } = new();
    }

    public class DetalleFacturaDto
    {
        public string Concepto { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal MontoDescuento { get; set; }
        public decimal MontoImpuesto { get; set; }
        public decimal TotalLinea { get; set; }
    }
}
