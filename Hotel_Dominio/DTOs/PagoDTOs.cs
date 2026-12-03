using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== PETICIONES =====================

    public class RegistrarPagoDto
    {
        [Required] public int ReservacionId { get; set; }
        [Range(0.01, 100000000)] public decimal Monto { get; set; }

        // Efectivo, Tarjeta o Transferencia
        [Required, MaxLength(20)] public string MetodoPago { get; set; } = string.Empty;

        // Obligatoria para Transferencia (número de comprobante) y Tarjeta (autorización del datáfono)
        [MaxLength(100)] public string? Referencia { get; set; }

        // Solo los últimos 4 dígitos de la tarjeta. NUNCA el número completo ni el CVV.
        [RegularExpression(@"^\d{4}$", ErrorMessage = "Deben ser exactamente 4 dígitos.")]
        public string? UltimosCuatro { get; set; }
    }

    public class ReversarPagoDto
    {
        [Required, MaxLength(80)] public string Motivo { get; set; } = string.Empty;
    }

    // ===================== RESPUESTAS =====================

    public class PagoDto
    {
        public int Id { get; set; }
        public int ReservacionId { get; set; }
        public string CodigoReservacion { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public string? Referencia { get; set; }
        public string? UltimosCuatro { get; set; }
        public string Estado { get; set; } = string.Empty;
        public int? PagoOrigenId { get; set; }
        public bool Reversado { get; set; }
        public string? Usuario { get; set; }
        public DateTime FechaPagoUtc { get; set; }
    }

    public class EstadoCuentaDto
    {
        public int ReservacionId { get; set; }
        public string CodigoReservacion { get; set; } = string.Empty;
        public int ClienteId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string EstadoReservacion { get; set; } = string.Empty;
        public decimal Hospedaje { get; set; }
        public decimal CargosAdicionales { get; set; }
        public decimal ConsumosRestaurante { get; set; }
        public decimal TotalCuenta { get; set; }
        public decimal TotalPagado { get; set; }
        public decimal Saldo { get; set; }
        public decimal AnticipoRequerido { get; set; }
        public bool AnticipoCubierto { get; set; }

        // Solo en el estado de cuenta previo al check-out: cargo por salida tardía que se aplicaría ahora
        public decimal LateCheckOutEstimado { get; set; }
        public decimal SaldoParaCheckOut { get; set; }
    }

    public class PagoRegistradoDto
    {
        public PagoDto Pago { get; set; } = new();
        public EstadoCuentaDto Cuenta { get; set; } = new();
        public bool ReservacionConfirmada { get; set; }
    }

    public class PagosReservacionDto
    {
        public EstadoCuentaDto Cuenta { get; set; } = new();
        public List<PagoDto> Pagos { get; set; } = new();
    }
}
