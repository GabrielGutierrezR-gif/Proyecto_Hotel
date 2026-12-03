using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Hotel_Utilitarios.Exportacion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hotel_API.Controllers
{
    // Todos los reportes aceptan ?formato=json (por defecto), ?formato=excel o ?formato=pdf
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]   // los roles van en cada endpoint (si se ponen aquí también, se exigen los dos)
    public class ReportesController : ControladorBase
    {
        private readonly IReporteLN _reporteLN;

        public ReportesController(IReporteLN reporteLN)
        {
            _reporteLN = reporteLN;
        }

        // GET api/Reportes/dashboard   -> indicadores para la pantalla principal
        [Authorize(Roles = "Admin,Supervisor,Auditor,Recepcionista,Cajero")]
        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard(CancellationToken ct)
        {
            return Responder(await _reporteLN.DashboardAsync(ct));
        }

        // GET api/Reportes/ocupacion?desde=2026-12-01&hasta=2026-12-31&formato=pdf
        [Authorize(Roles = "Admin,Supervisor,Auditor")]
        [HttpGet("ocupacion")]
        public async Task<IActionResult> Ocupacion([FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, [FromQuery] string? formato, CancellationToken ct)
        {
            return Salida(await _reporteLN.OcupacionAsync(desde, hasta, ct), formato, "ocupacion");
        }

        // GET api/Reportes/ingresos?desde=2026-12-01&hasta=2026-12-31&formato=excel
        [Authorize(Roles = "Admin,Supervisor,Auditor,Cajero")]
        [HttpGet("ingresos")]
        public async Task<IActionResult> Ingresos([FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, [FromQuery] string? formato, CancellationToken ct)
        {
            return Salida(await _reporteLN.IngresosAsync(desde, hasta, ct), formato, "ingresos");
        }

        // GET api/Reportes/platillos?desde=2026-12-01&hasta=2026-12-31&top=10
        [Authorize(Roles = "Admin,Supervisor,Auditor")]
        [HttpGet("platillos")]
        public async Task<IActionResult> Platillos([FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, [FromQuery] int top = 10,
            [FromQuery] string? formato = null, CancellationToken ct = default)
        {
            return Salida(await _reporteLN.PlatillosMasVendidosAsync(desde, hasta, top, ct), formato, "platillos-mas-vendidos");
        }

        // GET api/Reportes/habitaciones
        [Authorize(Roles = "Admin,Supervisor,Auditor,Recepcionista")]
        [HttpGet("habitaciones")]
        public async Task<IActionResult> Habitaciones([FromQuery] string? formato, CancellationToken ct)
        {
            return Salida(await _reporteLN.EstadoHabitacionesAsync(ct), formato, "estado-habitaciones");
        }

        // GET api/Reportes/clientes-frecuentes?top=10
        [Authorize(Roles = "Admin,Supervisor,Auditor")]
        [HttpGet("clientes-frecuentes")]
        public async Task<IActionResult> ClientesFrecuentes([FromQuery] int top = 10, [FromQuery] string? formato = null, CancellationToken ct = default)
        {
            return Salida(await _reporteLN.ClientesFrecuentesAsync(top, ct), formato, "clientes-frecuentes");
        }

        // GET api/Reportes/reservaciones?desde=2026-12-01&hasta=2026-12-31&estado=Confirmada
        [Authorize(Roles = "Admin,Supervisor,Auditor")]
        [HttpGet("reservaciones")]
        public async Task<IActionResult> Reservaciones([FromQuery] DateOnly desde, [FromQuery] DateOnly hasta, [FromQuery] string? estado,
            [FromQuery] string? formato, CancellationToken ct)
        {
            return Salida(await _reporteLN.ReservacionesAsync(desde, hasta, estado, ct), formato, "reservaciones");
        }

        // JSON, Excel o PDF según ?formato=
        private IActionResult Salida<T>(Respuesta<ResultadoReporte<T>> resultado, string? formato, string nombre)
        {
            if (!resultado.Exito || resultado.Datos == null)
                return Responder(resultado);

            var archivo = $"{nombre}-{DateTime.Now:yyyyMMdd-HHmm}";
            switch ((formato ?? "json").Trim().ToLowerInvariant())
            {
                case "excel":
                case "xlsx":
                    return File(ExportadorExcel.Generar(resultado.Datos.Tabla), ExportadorExcel.ContentType, archivo + ".xlsx");
                case "pdf":
                    return File(ExportadorPdf.Generar(resultado.Datos.Tabla), ExportadorPdf.ContentType, archivo + ".pdf");
                case "json":
                    return Responder(resultado);
                default:
                    return Responder(Respuesta<object>.Error("Formato inválido. Usa json, excel o pdf."));
            }
        }
    }
}
