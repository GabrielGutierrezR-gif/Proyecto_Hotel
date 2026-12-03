using System.Data;
using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    /*
     * PAGOS
     *  - Medios permitidos: Efectivo, Tarjeta (solo últimos 4 dígitos) y Transferencia (con referencia).
     *  - Abonos parciales: no se puede pagar más que el saldo pendiente.
     *  - Un pago confirmado nunca se borra ni se edita: se corrige con un Reverso (auditable).
     *  - Cuando lo pagado llega al anticipo requerido, la reservación pasa sola de PendientePago a Confirmada
     *    (volviendo a comprobar la disponibilidad dentro de la misma transacción).
     */
    public class PagoLN : IPagoLN
    {
        private static readonly string[] MetodosValidos = { "Efectivo", "Tarjeta", "Transferencia" };
        private static readonly string[] EstadosQueAceptanPagos = { "PendientePago", "Confirmada", "EnCurso" };

        private readonly HotelDbContext _context;
        private readonly PoliticasHotel _politicas;

        public PagoLN(HotelDbContext context, PoliticasHotel politicas)
        {
            _context = context;
            _politicas = politicas;
        }

        public async Task<Respuesta<PagoRegistradoDto>> RegistrarAsync(RegistrarPagoDto request, UsuarioActualDto usuario)
        {
            // ---------- Validaciones del medio de pago ----------
            var metodo = MetodosValidos.FirstOrDefault(m => m.Equals(request.MetodoPago?.Trim(), StringComparison.OrdinalIgnoreCase));
            var errores = new List<string>();

            if (metodo == null)
                errores.Add("El método de pago debe ser Efectivo, Tarjeta o Transferencia.");
            if (request.Monto <= 0)
                errores.Add("El monto debe ser mayor a 0.");
            if (metodo == "Tarjeta" && string.IsNullOrWhiteSpace(request.UltimosCuatro))
                errores.Add("Para pagos con tarjeta indica los últimos 4 dígitos (nunca el número completo).");
            if (metodo == "Transferencia" && string.IsNullOrWhiteSpace(request.Referencia))
                errores.Add("Para transferencias indica el número de referencia o comprobante.");
            if (metodo != "Tarjeta" && !string.IsNullOrWhiteSpace(request.UltimosCuatro))
                errores.Add("Los últimos 4 dígitos solo aplican a pagos con tarjeta.");

            if (errores.Count > 0)
                return Respuesta<PagoRegistradoDto>.Error("Datos de pago inválidos.", errores);

            var monto = ReglasHotel.Redondear(request.Monto);
            var referencia = ReglasHotel.Recortar(request.Referencia, 100);

            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var reservacion = await _context.Reservaciones
                .Include(r => r.Estado)
                .Include(r => r.ReservacionHabitaciones)
                .FirstOrDefaultAsync(r => r.Id == request.ReservacionId);

            if (reservacion == null)
                return Respuesta<PagoRegistradoDto>.NoEncontrado("La reservación no existe.");

            if (!EstadosQueAceptanPagos.Contains(reservacion.Estado.Codigo))
                return Respuesta<PagoRegistradoDto>.Error($"No se pueden registrar pagos en una reservación '{reservacion.Estado.Nombre}'.");

            // ---------- Evitar transacciones duplicadas ----------
            if (referencia != null && await _context.Pagos.AnyAsync(p =>
                    p.MetodoPago == metodo && p.Referencia == referencia && p.Tipo == "Abono"))
                return Respuesta<PagoRegistradoDto>.Conflicto($"Ya existe un pago por {metodo} con la referencia '{referencia}'.");

            // ---------- Saldo: no se permite pagar de más ----------
            var cuenta = (await ReglasHotel.CalcularCuentaAsync(_context, reservacion.Id))!;
            var saldoMaximo = cuenta.Saldo;
            if (reservacion.Estado.Codigo == "EnCurso")
                saldoMaximo += (await ReglasHotel.CalcularLateCheckOutAsync(_context, reservacion.Id, _politicas)).total;

            if (saldoMaximo <= 0)
                return Respuesta<PagoRegistradoDto>.Error("Esta reservación no tiene saldo pendiente.");
            if (monto > saldoMaximo)
                return Respuesta<PagoRegistradoDto>.Error($"El monto ({monto:N2}) supera el saldo pendiente ({saldoMaximo:N2}).");

            var estadoConfirmado = await _context.Estados.FirstAsync(e => e.Entidad == ReglasHotel.EntidadPago && e.Codigo == "Confirmado");

            var pago = new Pago
            {
                ReservacionId = reservacion.Id,
                EstadoId = estadoConfirmado.Id,
                Tipo = "Abono",
                Monto = monto,
                MetodoPago = metodo!,
                Referencia = referencia,
                UltimosCuatro = metodo == "Tarjeta" ? request.UltimosCuatro : null,
                UsuarioId = usuario.UsuarioId,
                FechaPagoUtc = DateTime.UtcNow
            };
            _context.Pagos.Add(pago);

            // ---------- Confirmación automática al cubrir el anticipo ----------
            var confirmada = false;
            string? aviso = null;
            if (reservacion.Estado.Codigo == "PendientePago" && cuenta.TotalPagado + monto >= reservacion.AnticipoRequerido)
            {
                var ocupadas = await ReglasHotel.HabitacionesOcupadasAsync(_context,
                    reservacion.ReservacionHabitaciones.Select(rh => rh.HabitacionId),
                    reservacion.FechaInicio, reservacion.FechaFin, excluirReservacionId: reservacion.Id);

                if (ocupadas.Count == 0)
                {
                    await ReglasHotel.CambiarEstadoReservacionAsync(_context, reservacion, "Confirmada",
                        $"Anticipo cubierto con pago de {monto:N2} ({metodo})", usuario.UsuarioId);
                    confirmada = true;
                }
                else
                {
                    aviso = $"El pago se registró, pero la reservación no se pudo confirmar: habitación(es) {string.Join(", ", ocupadas)} ocupada(s).";
                }
            }

            await _context.SaveChangesAsync();

            ReglasHotel.Auditar(_context, usuario.UsuarioId, "RegistrarPago", "Pagos", pago.Id,
                $"Reservación {reservacion.Codigo}; Monto {monto:N2}; Método {metodo}");
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            var resultado = new PagoRegistradoDto
            {
                Pago = (await ProyectarPagos(_context.Pagos.Where(p => p.Id == pago.Id)).FirstAsync()),
                Cuenta = (await ReglasHotel.CalcularCuentaAsync(_context, reservacion.Id))!,
                ReservacionConfirmada = confirmada
            };

            var mensaje = aviso ?? (confirmada
                ? $"Pago registrado. La reservación {reservacion.Codigo} quedó CONFIRMADA."
                : $"Pago registrado. Saldo pendiente: {resultado.Cuenta.Saldo:N2}.");

            return Respuesta<PagoRegistradoDto>.Ok(resultado, mensaje);
        }

        public async Task<Respuesta<PagoDto>> ReversarAsync(int pagoId, ReversarPagoDto request, UsuarioActualDto usuario)
        {
            if (string.IsNullOrWhiteSpace(request.Motivo))
                return Respuesta<PagoDto>.Error("Debes indicar el motivo del reverso.");

            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var original = await _context.Pagos
                .Include(p => p.Estado)
                .Include(p => p.Reservacion).ThenInclude(r => r.Estado)
                .FirstOrDefaultAsync(p => p.Id == pagoId);

            if (original == null)
                return Respuesta<PagoDto>.NoEncontrado("El pago no existe.");
            if (original.Tipo != "Abono")
                return Respuesta<PagoDto>.Error("Solo se pueden reversar abonos.");
            if (original.Estado.Codigo != "Confirmado")
                return Respuesta<PagoDto>.Error("Solo se pueden reversar pagos confirmados.");
            if (await _context.Pagos.AnyAsync(p => p.PagoOrigenId == pagoId))
                return Respuesta<PagoDto>.Conflicto("Este pago ya fue reversado.");
            if (original.Reservacion.Estado.Codigo == "Completada")
                return Respuesta<PagoDto>.Error("La reservación ya fue facturada; registra un ajuste en lugar de un reverso.");

            var reverso = new Pago
            {
                ReservacionId = original.ReservacionId,
                EstadoId = original.EstadoId,
                Tipo = "Reverso",
                Monto = original.Monto,
                MetodoPago = original.MetodoPago,
                Referencia = ReglasHotel.Recortar($"REVERSO: {request.Motivo}", 100),
                UltimosCuatro = original.UltimosCuatro,
                PagoOrigenId = original.Id,
                UsuarioId = usuario.UsuarioId,
                FechaPagoUtc = DateTime.UtcNow
            };
            _context.Pagos.Add(reverso);
            await _context.SaveChangesAsync();

            ReglasHotel.Auditar(_context, usuario.UsuarioId, "ReversarPago", "Pagos", reverso.Id,
                $"Reverso del pago {original.Id} ({original.Monto:N2}) de la reservación {original.Reservacion.Codigo}. Motivo: {request.Motivo.Trim()}");
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            var dto = await ProyectarPagos(_context.Pagos.Where(p => p.Id == reverso.Id)).FirstAsync();
            return Respuesta<PagoDto>.Ok(dto, $"Pago {original.Id} reversado por {original.Monto:N2}.");
        }

        public async Task<Respuesta<PagosReservacionDto>> ListarPorReservacionAsync(int reservacionId, UsuarioActualDto usuario)
        {
            if (!await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId, usuario))
                return Respuesta<PagosReservacionDto>.NoEncontrado("La reservación no existe.");

            var cuenta = await ReglasHotel.CalcularCuentaAsync(_context, reservacionId);
            if (cuenta == null)
                return Respuesta<PagosReservacionDto>.NoEncontrado("La reservación no existe.");

            var pagos = await ProyectarPagos(_context.Pagos
                    .Where(p => p.ReservacionId == reservacionId)
                    .OrderBy(p => p.FechaPagoUtc).ThenBy(p => p.Id))
                .ToListAsync();

            return Respuesta<PagosReservacionDto>.Ok(new PagosReservacionDto { Cuenta = cuenta, Pagos = pagos });
        }

        public async Task<Respuesta<EstadoCuentaDto>> EstadoCuentaAsync(int reservacionId, UsuarioActualDto usuario)
        {
            if (!await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId, usuario))
                return Respuesta<EstadoCuentaDto>.NoEncontrado("La reservación no existe.");

            var cuenta = await ReglasHotel.CalcularCuentaAsync(_context, reservacionId);
            return cuenta == null
                ? Respuesta<EstadoCuentaDto>.NoEncontrado("La reservación no existe.")
                : Respuesta<EstadoCuentaDto>.Ok(cuenta);
        }

        private static IQueryable<PagoDto> ProyectarPagos(IQueryable<Pago> query) =>
            query.AsNoTracking().Select(p => new PagoDto
            {
                Id = p.Id,
                ReservacionId = p.ReservacionId,
                CodigoReservacion = p.Reservacion.Codigo,
                Tipo = p.Tipo,
                Monto = p.Monto,
                MetodoPago = p.MetodoPago,
                Referencia = p.Referencia,
                UltimosCuatro = p.UltimosCuatro,
                Estado = p.Estado.Nombre,
                PagoOrigenId = p.PagoOrigenId,
                Reversado = p.InversePagoOrigen.Any(),
                Usuario = p.Usuario != null ? p.Usuario.NombreUsuario : null,
                FechaPagoUtc = p.FechaPagoUtc
            });
    }
}
