using System.Text.Json.Serialization;
using Hotel_Utilitarios.Exportacion;

namespace Hotel_Dominio.DTOs
{
    // Resultado de un reporte: las filas (JSON) + la tabla lista para exportar a PDF/Excel (no va en el JSON)
    public class ResultadoReporte<T>
    {
        public string Titulo { get; set; } = string.Empty;
        public string? Periodo { get; set; }
        public List<T> Filas { get; set; } = new();
        public Dictionary<string, decimal> Resumen { get; set; } = new();

        [JsonIgnore]
        public TablaReporte Tabla { get; set; } = new();
    }

    // Los nombres de las propiedades coinciden con las columnas de las vistas / procedimientos SQL

    public class DashboardDto
    {
        public int TotalHabitaciones { get; set; }
        public int HabitacionesOcupadas { get; set; }
        public int HabitacionesDisponibles { get; set; }
        public int HabitacionesEnLimpieza { get; set; }
        public int HabitacionesFueraServicio { get; set; }
        public decimal PorcentajeOcupacion { get; set; }
        public int LlegadasHoy { get; set; }
        public int SalidasHoy { get; set; }
        public int ReservacionesPendientesPago { get; set; }
        public decimal IngresosHoy { get; set; }
        public decimal IngresosMes { get; set; }
        public int PedidosActivos { get; set; }
    }

    public class OcupacionDiaDto
    {
        public DateOnly Fecha { get; set; }
        public int HabitacionesActivas { get; set; }
        public int HabitacionesOcupadas { get; set; }
        public decimal PorcentajeOcupacion { get; set; }
    }

    public class IngresoDiaDto
    {
        public DateOnly Fecha { get; set; }
        public string MetodoPago { get; set; } = string.Empty;
        public decimal Abonos { get; set; }
        public decimal Reversos { get; set; }
        public decimal Neto { get; set; }
        public int CantidadPagos { get; set; }
    }

    public class PlatilloVendidoDto
    {
        public int PlatilloId { get; set; }
        public string Platillo { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int CantidadVendida { get; set; }
        public decimal Ingresos { get; set; }
    }

    public class EstadoHabitacionReporteDto
    {
        public int HabitacionId { get; set; }
        public string Numero { get; set; } = string.Empty;
        public int Piso { get; set; }
        public string TipoHabitacion { get; set; } = string.Empty;
        public string Estado { get; set; } = string.Empty;
        public decimal PrecioPorNoche { get; set; }
        public bool Activo { get; set; }
        public string? HuespedActual { get; set; }
        public DateOnly? FechaSalida { get; set; }
    }

    public class ClienteFrecuenteDto
    {
        public int ClienteId { get; set; }
        public string Cliente { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string TipoCliente { get; set; } = string.Empty;
        public int Reservaciones { get; set; }
        public int Noches { get; set; }
        public decimal MontoTotal { get; set; }
        public DateOnly? UltimaVisita { get; set; }
    }

    public class ReservacionReporteDto
    {
        public int ReservacionId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Cliente { get; set; } = string.Empty;
        public DateOnly FechaInicio { get; set; }
        public DateOnly FechaFin { get; set; }
        public int Noches { get; set; }
        public int CantidadAdultos { get; set; }
        public int CantidadNinos { get; set; }
        public string Estado { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public decimal Saldo { get; set; }
        public DateTime FechaCreacionUtc { get; set; }
    }
}
