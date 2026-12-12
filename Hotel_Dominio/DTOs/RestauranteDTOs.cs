using System.ComponentModel.DataAnnotations;

namespace Hotel_Dominio.DTOs
{
    // ===================== MENÚ =====================

    public class CategoriaMenuDto
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public bool Activo { get; set; }
        public List<PlatilloDto> Platillos { get; set; } = new();
    }

    public class PlatilloDto
    {
        public int Id { get; set; }
        public int CategoriaId { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string? Descripcion { get; set; }
        public decimal Precio { get; set; }
        public int TiempoPreparacionMin { get; set; }
        public string? ImagenUrl { get; set; }
        public bool Disponible { get; set; }
        public bool Activo { get; set; }
    }

    public class GuardarPlatilloDto
    {
        [Required] public int CategoriaId { get; set; }
        [Required, MaxLength(100)] public string Nombre { get; set; } = string.Empty;
        [MaxLength(500)] public string? Descripcion { get; set; }
        [Range(0.01, 1000000)] public decimal Precio { get; set; }
        [Range(1, 600)] public int TiempoPreparacionMin { get; set; } = 15;
        [MaxLength(400)] public string? ImagenUrl { get; set; }
        public bool Disponible { get; set; } = true;
        public bool Activo { get; set; } = true;
    }

    public class GuardarCategoriaDto
    {
        [Required, MaxLength(50)] public string Nombre { get; set; } = string.Empty;
        public bool Activo { get; set; } = true;
    }

    public class DisponibilidadPlatilloDto
    {
        public bool Disponible { get; set; }
    }

    // ===================== PEDIDOS: PETICIONES =====================

    public class ItemPedidoDto
    {
        [Required] public int PlatilloId { get; set; }
        [Range(1, 50)] public int Cantidad { get; set; } = 1;
    }

    public class CrearPedidoDto
    {
        // Solo para el personal: a nombre de qué cliente. Un huésped siempre pide a su nombre.
        public int? ClienteId { get; set; }

        // RoomService, Mesa o Piscina
        [Required, MaxLength(15)] public string Modalidad { get; set; } = "RoomService";

        // Obligatoria para RoomService: debe tener una estadía activa (check-in hecho)
        public int? HabitacionId { get; set; }

        // true = se suma a la cuenta de la habitación y se paga en el check-out
        public bool CargoAHabitacion { get; set; } = true;

        // Para programar el pedido (ej. desayuno a las 7:00). Hora local; debe ser futura.
        public DateTime? FechaHoraDeseada { get; set; }

        [MaxLength(30)] public string? CodigoDescuento { get; set; }
        [MaxLength(500)] public string? Instrucciones { get; set; }

        [MinLength(1)] public List<ItemPedidoDto> Items { get; set; } = new();
    }

    public class CambiarEstadoPedidoDto
    {
        // Confirmado, EnPreparacion, Listo, EnCamino, Entregado, Cancelado
        [Required] public string CodigoEstado { get; set; } = string.Empty;
        [MaxLength(300)] public string? Motivo { get; set; }
    }

    public class FiltroPedidosDto
    {
        public string? CodigoEstado { get; set; }
        public string? Modalidad { get; set; }
        public int? ReservacionId { get; set; }
        public DateOnly? Desde { get; set; }
        public DateOnly? Hasta { get; set; }
        public int Pagina { get; set; } = 1;
        public int TamanoPagina { get; set; } = 20;
    }

    // ===================== PEDIDOS: RESPUESTAS =====================

    public class PedidoDto
    {
        public int Id { get; set; }
        public int ClienteId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public int? ReservacionId { get; set; }
        public string? CodigoReservacion { get; set; }
        public string? Habitacion { get; set; }
        public string Modalidad { get; set; } = string.Empty;
        public bool CargoAHabitacion { get; set; }
        public string EstadoCodigo { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public DateTime FechaPedidoUtc { get; set; }
        public DateTime? FechaHoraDeseadaUtc { get; set; }
        public DateTime? FechaListoUtc { get; set; }
        public int TiempoEstimadoMin { get; set; }
        public string? Instrucciones { get; set; }
        public string? Descuento { get; set; }
        public decimal Subtotal { get; set; }
        public decimal MontoDescuento { get; set; }
        public decimal Recargo { get; set; }
        public decimal MontoImpuestos { get; set; }
        public decimal Total { get; set; }
        public List<DetallePedidoDto> Detalle { get; set; } = new();
    }

    public class DetallePedidoDto
    {
        public int PlatilloId { get; set; }
        public string Platillo { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal { get; set; }
    }
}
