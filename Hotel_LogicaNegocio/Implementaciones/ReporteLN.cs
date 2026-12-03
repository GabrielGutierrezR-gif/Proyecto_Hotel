using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Hotel_Utilitarios.Exportacion;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    /*
     * REPORTES Y DASHBOARD
     * Usan las vistas, funciones y procedimientos del script ObjetosBD_Reportes.sql
     * (sp_DashboardResumen, sp_ReporteOcupacion, sp_ReporteIngresos, sp_PlatillosMasVendidos,
     *  vw_EstadoHabitaciones, vw_ClientesFrecuentes, vw_ReservacionesDetalle).
     * Las consultas son parametrizadas (EF convierte {valor} en parámetros SQL: no hay inyección SQL).
     */
    public class ReporteLN : IReporteLN
    {
        private const int MaximoDias = 366;
        private readonly HotelDbContext _context;

        public ReporteLN(HotelDbContext context)
        {
            _context = context;
        }

        public async Task<Respuesta<DashboardDto>> DashboardAsync(CancellationToken ct = default)
        {
            var hoy = DateOnly.FromDateTime(DateTime.Now);
            var datos = await _context.Database
                .SqlQuery<DashboardDto>($"EXEC dbo.sp_DashboardResumen @Hoy = {hoy}")
                .ToListAsync(ct);

            return Respuesta<DashboardDto>.Ok(datos.FirstOrDefault() ?? new DashboardDto());
        }

        public async Task<Respuesta<ResultadoReporte<OcupacionDiaDto>>> OcupacionAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
        {
            var error = ValidarRango<OcupacionDiaDto>(desde, hasta);
            if (error != null) return error;

            var filas = await _context.Database
                .SqlQuery<OcupacionDiaDto>($"EXEC dbo.sp_ReporteOcupacion @Desde = {desde}, @Hasta = {hasta}")
                .ToListAsync(ct);

            var promedio = filas.Count == 0 ? 0m : ReglasHotel.Redondear(filas.Average(f => f.PorcentajeOcupacion));
            var resultado = Crear("Reporte de ocupación", desde, hasta, filas,
                new() { "Fecha", "Habitaciones activas", "Ocupadas", "% Ocupación" },
                f => new object?[] { f.Fecha, f.HabitacionesActivas, f.HabitacionesOcupadas, f.PorcentajeOcupacion });

            resultado.Resumen["PromedioOcupacion"] = promedio;
            resultado.Resumen["NochesOcupadas"] = filas.Sum(f => f.HabitacionesOcupadas);
            resultado.Tabla.Totales = new object?[] { "Promedio", null, filas.Sum(f => f.HabitacionesOcupadas), promedio };

            return Respuesta<ResultadoReporte<OcupacionDiaDto>>.Ok(resultado);
        }

        public async Task<Respuesta<ResultadoReporte<IngresoDiaDto>>> IngresosAsync(DateOnly desde, DateOnly hasta, CancellationToken ct = default)
        {
            var error = ValidarRango<IngresoDiaDto>(desde, hasta);
            if (error != null) return error;

            var filas = await _context.Database
                .SqlQuery<IngresoDiaDto>($"EXEC dbo.sp_ReporteIngresos @Desde = {desde}, @Hasta = {hasta}")
                .ToListAsync(ct);

            var resultado = Crear("Reporte de ingresos", desde, hasta, filas,
                new() { "Fecha", "Método de pago", "Abonos", "Reversos", "Neto", "Cantidad de pagos" },
                f => new object?[] { f.Fecha, f.MetodoPago, f.Abonos, f.Reversos, f.Neto, f.CantidadPagos });

            foreach (var grupo in filas.GroupBy(f => f.MetodoPago))
                resultado.Resumen[grupo.Key] = grupo.Sum(f => f.Neto);
            resultado.Resumen["Total"] = filas.Sum(f => f.Neto);

            resultado.Tabla.Totales = new object?[]
            {
                "TOTAL", null, filas.Sum(f => f.Abonos), filas.Sum(f => f.Reversos), filas.Sum(f => f.Neto), filas.Sum(f => f.CantidadPagos)
            };

            return Respuesta<ResultadoReporte<IngresoDiaDto>>.Ok(resultado);
        }

        public async Task<Respuesta<ResultadoReporte<PlatilloVendidoDto>>> PlatillosMasVendidosAsync(DateOnly desde, DateOnly hasta, int top, CancellationToken ct = default)
        {
            var error = ValidarRango<PlatilloVendidoDto>(desde, hasta);
            if (error != null) return error;
            top = Math.Clamp(top, 1, 100);

            var filas = await _context.Database
                .SqlQuery<PlatilloVendidoDto>($"EXEC dbo.sp_PlatillosMasVendidos @Desde = {desde}, @Hasta = {hasta}, @Top = {top}")
                .ToListAsync(ct);

            var resultado = Crear($"Top {top} platillos más vendidos", desde, hasta, filas,
                new() { "Platillo", "Categoría", "Cantidad vendida", "Ingresos" },
                f => new object?[] { f.Platillo, f.Categoria, f.CantidadVendida, f.Ingresos });

            resultado.Resumen["TotalUnidades"] = filas.Sum(f => f.CantidadVendida);
            resultado.Resumen["TotalIngresos"] = filas.Sum(f => f.Ingresos);
            resultado.Tabla.Totales = new object?[] { "TOTAL", null, filas.Sum(f => f.CantidadVendida), filas.Sum(f => f.Ingresos) };

            return Respuesta<ResultadoReporte<PlatilloVendidoDto>>.Ok(resultado);
        }

        public async Task<Respuesta<ResultadoReporte<EstadoHabitacionReporteDto>>> EstadoHabitacionesAsync(CancellationToken ct = default)
        {
            var filas = await _context.Database
                .SqlQuery<EstadoHabitacionReporteDto>($@"SELECT HabitacionId, Numero, Piso, TipoHabitacion, Estado, PrecioPorNoche, Activo, HuespedActual, FechaSalida
                    FROM dbo.vw_EstadoHabitaciones")
                .ToListAsync(ct);
            filas = filas.OrderBy(f => f.Piso).ThenBy(f => f.Numero).ToList();

            var resultado = Crear("Estado de las habitaciones", null, null, filas,
                new() { "Número", "Piso", "Tipo", "Estado", "Precio/noche", "Huésped actual", "Salida" },
                f => new object?[] { f.Numero, f.Piso, f.TipoHabitacion, f.Estado, f.PrecioPorNoche, f.HuespedActual, f.FechaSalida });
            resultado.Periodo = $"Al {DateTime.Now:dd/MM/yyyy HH:mm}";
            resultado.Tabla.Subtitulo = resultado.Periodo;

            foreach (var grupo in filas.Where(f => f.Activo).GroupBy(f => f.Estado))
                resultado.Resumen[grupo.Key] = grupo.Count();

            return Respuesta<ResultadoReporte<EstadoHabitacionReporteDto>>.Ok(resultado);
        }

        public async Task<Respuesta<ResultadoReporte<ClienteFrecuenteDto>>> ClientesFrecuentesAsync(int top, CancellationToken ct = default)
        {
            top = Math.Clamp(top, 1, 100);
            var filas = await _context.Database
                .SqlQuery<ClienteFrecuenteDto>($@"SELECT TOP ({top}) ClienteId, Cliente, Email, TipoCliente, Reservaciones, Noches, MontoTotal, UltimaVisita
                    FROM dbo.vw_ClientesFrecuentes
                    ORDER BY Reservaciones DESC, MontoTotal DESC")
                .ToListAsync(ct);

            var resultado = Crear($"Top {top} clientes frecuentes", null, null, filas,
                new() { "Cliente", "Email", "Tipo", "Reservaciones", "Noches", "Monto total", "Última visita" },
                f => new object?[] { f.Cliente, f.Email, f.TipoCliente, f.Reservaciones, f.Noches, f.MontoTotal, f.UltimaVisita });

            resultado.Resumen["MontoTotal"] = filas.Sum(f => f.MontoTotal);
            return Respuesta<ResultadoReporte<ClienteFrecuenteDto>>.Ok(resultado);
        }

        public async Task<Respuesta<ResultadoReporte<ReservacionReporteDto>>> ReservacionesAsync(DateOnly desde, DateOnly hasta, string? estado, CancellationToken ct = default)
        {
            var error = ValidarRango<ReservacionReporteDto>(desde, hasta);
            if (error != null) return error;

            var filas = await _context.Database
                .SqlQuery<ReservacionReporteDto>($@"SELECT ReservacionId, Codigo, Cliente, FechaInicio, FechaFin, Noches, CantidadAdultos, CantidadNinos,
                           Estado, Total, Saldo, FechaCreacionUtc
                    FROM dbo.vw_ReservacionesDetalle
                    WHERE FechaInicio <= {hasta} AND FechaFin >= {desde}")
                .ToListAsync(ct);

            if (!string.IsNullOrWhiteSpace(estado))
                filas = filas.Where(f => f.Estado.Replace(" ", "").Equals(estado.Replace(" ", ""), StringComparison.OrdinalIgnoreCase)).ToList();
            filas = filas.OrderBy(f => f.FechaInicio).ThenBy(f => f.Codigo).ToList();

            var resultado = Crear("Reporte de reservaciones", desde, hasta, filas,
                new() { "Código", "Cliente", "Entrada", "Salida", "Noches", "Adultos", "Niños", "Estado", "Total", "Saldo" },
                f => new object?[] { f.Codigo, f.Cliente, f.FechaInicio, f.FechaFin, f.Noches, f.CantidadAdultos, f.CantidadNinos, f.Estado, f.Total, f.Saldo });

            resultado.Resumen["Reservaciones"] = filas.Count;
            resultado.Resumen["Total"] = filas.Sum(f => f.Total);
            resultado.Resumen["SaldoPendiente"] = filas.Where(f => f.Saldo > 0).Sum(f => f.Saldo);
            resultado.Tabla.Totales = new object?[]
            {
                $"{filas.Count} reservación(es)", null, null, null, filas.Sum(f => f.Noches), filas.Sum(f => f.CantidadAdultos),
                filas.Sum(f => f.CantidadNinos), null, filas.Sum(f => f.Total), filas.Sum(f => f.Saldo)
            };

            return Respuesta<ResultadoReporte<ReservacionReporteDto>>.Ok(resultado);
        }

        // ------------------------------------------------------------------

        private static Respuesta<ResultadoReporte<T>>? ValidarRango<T>(DateOnly desde, DateOnly hasta)
        {
            if (hasta < desde)
                return Respuesta<ResultadoReporte<T>>.Error("La fecha 'hasta' debe ser igual o posterior a 'desde'.");
            if (hasta.DayNumber - desde.DayNumber > MaximoDias)
                return Respuesta<ResultadoReporte<T>>.Error($"El rango máximo es de {MaximoDias} días.");
            return null;
        }

        private static ResultadoReporte<T> Crear<T>(string titulo, DateOnly? desde, DateOnly? hasta, List<T> filas,
            List<string> columnas, Func<T, object?[]> fila)
        {
            var periodo = desde.HasValue && hasta.HasValue ? $"Del {desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}" : null;
            return new ResultadoReporte<T>
            {
                Titulo = titulo,
                Periodo = periodo,
                Filas = filas,
                Tabla = new TablaReporte
                {
                    Titulo = titulo,
                    Subtitulo = periodo,
                    Columnas = columnas,
                    Filas = filas.Select(fila).ToList()
                }
            };
        }
    }
}
