using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    // Reglas de negocio compartidas por Reservaciones, Pagos y Estadías.
    // Estos métodos NO llaman SaveChanges: el que los usa guarda todo junto (en su transacción).
    public static class ReglasHotel
    {
        public const string EntidadReservacion = "Reservacion";
        public const string EntidadHabitacion = "Habitacion";
        public const string EntidadPago = "Pago";
        public const string EntidadPedido = "Pedido";

        // Reservaciones que ya NO ocupan la habitación
        public static readonly string[] ReservacionesQueLiberan = { "Cancelada", "Completada" };

        // Estados de habitación que impiden reservarla
        public static readonly string[] HabitacionesNoReservables = { "EnMantenimiento", "Bloqueada" };

        public static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

        // ------------------------------------------------------------------
        // Estado de cuenta: hospedaje + cargos + restaurante - pagos
        // ------------------------------------------------------------------
        public static async Task<EstadoCuentaDto?> CalcularCuentaAsync(HotelDbContext context, int reservacionId, CancellationToken ct = default)
        {
            var r = await context.Reservaciones.AsNoTracking()
                .Where(x => x.Id == reservacionId)
                .Select(x => new
                {
                    x.Id,
                    x.Codigo,
                    x.ClienteId,
                    Cliente = x.Cliente.Nombres + " " + x.Cliente.Apellidos,
                    Estado = x.Estado.Codigo,
                    x.Total,
                    x.AnticipoRequerido
                })
                .FirstOrDefaultAsync(ct);

            if (r == null) return null;

            var cargos = await context.CargosAdicionales.AsNoTracking()
                .Where(c => c.ReservacionId == reservacionId)
                .SumAsync(c => (decimal?)c.Total, ct) ?? 0m;

            var restaurante = await context.PedidosRestaurantes.AsNoTracking()
                .Where(p => p.ReservacionId == reservacionId && p.CargoAhabitacion && p.Estado.Codigo != "Cancelado")
                .SumAsync(p => (decimal?)p.Total, ct) ?? 0m;

            var pagado = await PagadoAsync(context, reservacionId, ct);
            var totalCuenta = r.Total + cargos + restaurante;

            return new EstadoCuentaDto
            {
                ReservacionId = r.Id,
                CodigoReservacion = r.Codigo,
                ClienteId = r.ClienteId,
                Cliente = r.Cliente,
                EstadoReservacion = r.Estado,
                Hospedaje = r.Total,
                CargosAdicionales = cargos,
                ConsumosRestaurante = restaurante,
                TotalCuenta = totalCuenta,
                TotalPagado = pagado,
                Saldo = totalCuenta - pagado,
                AnticipoRequerido = r.AnticipoRequerido,
                AnticipoCubierto = pagado >= r.AnticipoRequerido
            };
        }

        // Abonos confirmados menos reversos
        public static async Task<decimal> PagadoAsync(HotelDbContext context, int reservacionId, CancellationToken ct = default)
        {
            return await context.Pagos.AsNoTracking()
                .Where(p => p.ReservacionId == reservacionId && p.Estado.Codigo == "Confirmado")
                .SumAsync(p => (decimal?)(p.Tipo == "Reverso" ? -p.Monto : p.Monto), ct) ?? 0m;
        }

        // ------------------------------------------------------------------
        // Disponibilidad: regla [entrada, salida). Hay traslape si nuevaEntrada < salidaExistente y nuevaSalida > entradaExistente
        // ------------------------------------------------------------------
        public static async Task<List<string>> HabitacionesOcupadasAsync(
            HotelDbContext context, IEnumerable<int> habitacionIds, DateOnly inicio, DateOnly fin,
            int? excluirReservacionId = null, CancellationToken ct = default)
        {
            var ids = habitacionIds.ToList();
            return await context.ReservacionHabitaciones.AsNoTracking()
                .Where(rh => ids.Contains(rh.HabitacionId)
                          && rh.ReservacionId != excluirReservacionId
                          && inicio < rh.Reservacion.FechaFin
                          && fin > rh.Reservacion.FechaInicio
                          && !ReservacionesQueLiberan.Contains(rh.Reservacion.Estado.Codigo))
                .Select(rh => rh.Habitacion.Numero)
                .Distinct()
                .ToListAsync(ct);
        }

        // ------------------------------------------------------------------
        // Cambios de estado con su historial
        // ------------------------------------------------------------------
        public static async Task<Estado> CambiarEstadoReservacionAsync(
            HotelDbContext context, Reservacione reservacion, string codigoNuevo, string? motivo, int? usuarioId, CancellationToken ct = default)
        {
            var nuevo = await context.Estados.FirstAsync(e => e.Entidad == EntidadReservacion && e.Codigo == codigoNuevo, ct);

            context.HistorialReservacions.Add(new HistorialReservacion
            {
                ReservacionId = reservacion.Id,
                EstadoAnteriorId = reservacion.EstadoId,
                EstadoNuevoId = nuevo.Id,
                UsuarioId = usuarioId,
                Motivo = Recortar(motivo, 300),
                FechaUtc = DateTime.UtcNow
            });

            reservacion.EstadoId = nuevo.Id;
            return nuevo;
        }

        public static async Task CambiarEstadoHabitacionAsync(
            HotelDbContext context, Habitacione habitacion, string codigoNuevo, string? motivo, int? usuarioId, CancellationToken ct = default)
        {
            var nuevo = await context.Estados.FirstAsync(e => e.Entidad == EntidadHabitacion && e.Codigo == codigoNuevo, ct);
            if (habitacion.EstadoId == nuevo.Id) return;

            context.HistorialEstadoHabitacions.Add(new HistorialEstadoHabitacion
            {
                HabitacionId = habitacion.Id,
                EstadoAnteriorId = habitacion.EstadoId,
                EstadoNuevoId = nuevo.Id,
                UsuarioId = usuarioId,
                Motivo = Recortar(motivo, 300),
                FechaUtc = DateTime.UtcNow
            });

            habitacion.EstadoId = nuevo.Id;
        }

        // ------------------------------------------------------------------
        // Salida tardía: si ya pasó la hora de check-out del día de salida (o días después)
        // se cobra un % de la tarifa de una noche + el impuesto de la reservación
        // ------------------------------------------------------------------
        public static async Task<(decimal subtotal, decimal impuesto, decimal total)> CalcularLateCheckOutAsync(
            HotelDbContext context, int reservacionId, PoliticasHotel politicas, CancellationToken ct = default)
        {
            var datos = await context.Reservaciones.AsNoTracking()
                .Where(r => r.Id == reservacionId)
                .Select(r => new
                {
                    r.FechaFin,
                    PorcentajeImpuesto = r.Impuesto.Porcentaje,
                    TarifaNoche = r.ReservacionHabitaciones.Sum(rh => (decimal?)rh.TarifaFinalNoche) ?? 0m,
                    YaCobrado = r.CargosAdicionales.Any(c => c.Tipo == "LateCheckOut")
                })
                .FirstOrDefaultAsync(ct);

            if (datos == null || datos.YaCobrado) return (0m, 0m, 0m);

            var ahora = DateTime.Now; // hora local del hotel
            var limite = datos.FechaFin.ToDateTime(new TimeOnly(Math.Clamp(politicas.HoraCheckOut, 0, 23), 0));
            if (ahora <= limite) return (0m, 0m, 0m);

            var subtotal = Redondear(datos.TarifaNoche * politicas.PorcentajeLateCheckOut / 100m);
            var impuesto = Redondear(subtotal * datos.PorcentajeImpuesto / 100m);
            return (subtotal, impuesto, subtotal + impuesto);
        }

        // ------------------------------------------------------------------
        // Propiedad del recurso: el personal ve todo; un huésped solo lo de su propio cliente
        // ------------------------------------------------------------------
        public static async Task<bool> PuedeVerReservacionAsync(HotelDbContext context, int reservacionId, UsuarioActualDto usuario, CancellationToken ct = default)
        {
            if (usuario.EsPersonal) return true;
            if (usuario.UsuarioId == null) return false;

            var clienteId = await context.Usuarios
                .Where(u => u.Id == usuario.UsuarioId.Value)
                .Select(u => u.ClienteId)
                .FirstOrDefaultAsync(ct);

            return clienteId != null
                && await context.Reservaciones.AnyAsync(r => r.Id == reservacionId && r.ClienteId == clienteId.Value, ct);
        }

        // ------------------------------------------------------------------
        // Auditoría (sin contraseñas, tokens ni datos de tarjeta)
        // ------------------------------------------------------------------
        public static void Auditar(HotelDbContext context, int? usuarioId, string accion, string entidad, int entidadId, string? datos = null)
        {
            context.Auditoria.Add(new Auditorium
            {
                UsuarioId = usuarioId,
                Accion = Recortar(accion, 50)!,
                Entidad = Recortar(entidad, 50)!,
                EntidadId = entidadId,
                FechaUtc = DateTime.UtcNow,
                Datos = datos
            });
        }

        public static string? Recortar(string? texto, int maximo)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            texto = texto.Trim();
            return texto.Length <= maximo ? texto : texto[..maximo];
        }
    }
}
