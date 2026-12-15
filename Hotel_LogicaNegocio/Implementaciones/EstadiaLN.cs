using System.Data;
using System.Security.Cryptography;
using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    /*
     * ESTADÍAS
     *  Check-in : reservación Confirmada + identidad verificada + fecha de entrada (hasta el día antes de la salida).
     *             Reservación -> EnCurso, habitaciones -> Ocupada, se genera código de acceso. Todo en una transacción.
     *  Check-out: reservación EnCurso. Se agrega el Late Check-out si corresponde, se consolida
     *             hospedaje + cargos + restaurante y se exige saldo 0. Reservación -> Completada,
     *             habitaciones -> EnLimpieza, se emite la factura y se envía por correo.
     */
    public class EstadiaLN : IEstadiaLN
    {
        private static readonly string[] HabitacionesListasParaCheckIn = { "Disponible", "Reservada" };

        private readonly HotelDbContext _context;
        private readonly IEmailServicio _email;
        private readonly PoliticasHotel _politicas;

        public EstadiaLN(HotelDbContext context, IEmailServicio email, PoliticasHotel politicas)
        {
            _context = context;
            _email = email;
            _politicas = politicas;
        }

        // ==================================================================
        // CHECK-IN
        // ==================================================================

        public async Task<Respuesta<EstadiaDto>> CheckInAsync(CheckInDto request, UsuarioActualDto usuario)
        {
            if (usuario.UsuarioId == null)
                return Respuesta<EstadiaDto>.Prohibido("No se pudo identificar al usuario que hace el check-in.");
            if (!request.IdentidadVerificada)
                return Respuesta<EstadiaDto>.Error("Debes verificar la identidad del titular y los huéspedes (IdentidadVerificada = true).");

            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var reservacion = await _context.Reservaciones
                .Include(r => r.Estado)
                .Include(r => r.Estadia)
                .Include(r => r.ReservacionHabitaciones).ThenInclude(rh => rh.Habitacion).ThenInclude(h => h.Estado)
                .FirstOrDefaultAsync(r => r.Id == request.ReservacionId);

            if (reservacion == null)
                return Respuesta<EstadiaDto>.NoEncontrado("La reservación no existe.");

            switch (reservacion.Estado.Codigo)
            {
                case "Confirmada":
                    break;
                case "PendientePago":
                    return Respuesta<EstadiaDto>.Error("La reservación aún no está confirmada: falta pagar el anticipo.");
                case "EnCurso":
                    return Respuesta<EstadiaDto>.Conflicto("Esta reservación ya tiene check-in.");
                default:
                    return Respuesta<EstadiaDto>.Error($"No se puede hacer check-in de una reservación '{reservacion.Estado.Nombre}'.");
            }

            if (reservacion.Estadia != null)
                return Respuesta<EstadiaDto>.Conflicto("Esta reservación ya tiene una estadía registrada.");

            var hoy = DateOnly.FromDateTime(DateTime.Now);
            if (hoy < reservacion.FechaInicio)
                return Respuesta<EstadiaDto>.Error($"Aún no es la fecha de entrada ({reservacion.FechaInicio:dd/MM/yyyy}).");
            if (hoy >= reservacion.FechaFin)
                return Respuesta<EstadiaDto>.Error($"La fecha de salida ({reservacion.FechaFin:dd/MM/yyyy}) ya pasó; no se puede hacer check-in.");

            var errores = reservacion.ReservacionHabitaciones
                .Where(rh => !HabitacionesListasParaCheckIn.Contains(rh.Habitacion.Estado.Codigo))
                .Select(rh => $"La habitación {rh.Habitacion.Numero} está '{rh.Habitacion.Estado.Nombre}'.")
                .ToList();
            if (errores.Count > 0)
                return Respuesta<EstadiaDto>.Conflicto("Hay habitaciones que no están listas para recibir huéspedes.", errores);

            var estadia = new Estadia
            {
                ReservacionId = reservacion.Id,
                CheckInRealUtc = DateTime.UtcNow,
                UsuarioCheckInId = usuario.UsuarioId.Value,
                CodigoAcceso = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6")
            };
            _context.Estadias.Add(estadia);

            var motivo = $"Check-in reservación {reservacion.Codigo}" +
                         (string.IsNullOrWhiteSpace(request.Observaciones) ? "" : $". {request.Observaciones.Trim()}");

            await ReglasHotel.CambiarEstadoReservacionAsync(_context, reservacion, "EnCurso", motivo, usuario.UsuarioId);
            foreach (var rh in reservacion.ReservacionHabitaciones)
                await ReglasHotel.CambiarEstadoHabitacionAsync(_context, rh.Habitacion, "Ocupada", motivo, usuario.UsuarioId);

            await _context.SaveChangesAsync();
            ReglasHotel.Auditar(_context, usuario.UsuarioId, "CheckIn", "Estadias", estadia.Id, $"Reservación {reservacion.Codigo}");
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            var dto = await ProyectarEstadias(_context.Estadias.Where(e => e.Id == estadia.Id)).FirstAsync();
            return Respuesta<EstadiaDto>.Ok(dto, $"Entrada registrada. C\u00f3digo de acceso: {estadia.CodigoAcceso}.");
        }

        // ==================================================================
        // CHECK-OUT
        // ==================================================================

        public async Task<Respuesta<EstadoCuentaDto>> EstadoCuentaCheckOutAsync(int reservacionId, UsuarioActualDto usuario)
        {
            if (!await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId, usuario))
                return Respuesta<EstadoCuentaDto>.NoEncontrado("La reservación no existe.");

            var cuenta = await ReglasHotel.CalcularCuentaAsync(_context, reservacionId);
            if (cuenta == null)
                return Respuesta<EstadoCuentaDto>.NoEncontrado("La reservación no existe.");

            if (cuenta.EstadoReservacion == "EnCurso")
                cuenta.LateCheckOutEstimado = (await ReglasHotel.CalcularLateCheckOutAsync(_context, reservacionId, _politicas)).total;
            cuenta.SaldoParaCheckOut = cuenta.Saldo + cuenta.LateCheckOutEstimado;

            var mensaje = cuenta.SaldoParaCheckOut > 0
                ? $"Para hacer el check-out se deben pagar {cuenta.SaldoParaCheckOut:N2}."
                : "La cuenta está al día.";
            return Respuesta<EstadoCuentaDto>.Ok(cuenta, mensaje);
        }

        public async Task<Respuesta<CheckOutResultadoDto>> CheckOutAsync(CheckOutDto request, UsuarioActualDto usuario, bool puedeExonerar)
        {
            if (usuario.UsuarioId == null)
                return Respuesta<CheckOutResultadoDto>.Prohibido("No se pudo identificar al usuario que hace el check-out.");
            if (!request.CobrarLateCheckOut && !puedeExonerar)
                return Respuesta<CheckOutResultadoDto>.Prohibido("Solo un Supervisor o Admin puede exonerar el cargo por salida tardía.");

            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var reservacion = await _context.Reservaciones
                .Include(r => r.Estado)
                .Include(r => r.Estadia)
                .Include(r => r.Cliente)
                .Include(r => r.ReservacionHabitaciones).ThenInclude(rh => rh.Habitacion).ThenInclude(h => h.TipoHabitacion)
                .AsSplitQuery()
                .FirstOrDefaultAsync(r => r.Id == request.ReservacionId);

            if (reservacion == null)
                return Respuesta<CheckOutResultadoDto>.NoEncontrado("La reservación no existe.");
            if (reservacion.Estado.Codigo != "EnCurso" || reservacion.Estadia == null)
                return Respuesta<CheckOutResultadoDto>.Error($"Solo se puede hacer check-out de una reservación En Curso (con check-in). Esta está '{reservacion.Estado.Nombre}'.");
            if (reservacion.Estadia.CheckOutRealUtc != null)
                return Respuesta<CheckOutResultadoDto>.Conflicto("Esta estadía ya tiene check-out.");

            // ---------- 1. Late check-out ----------
            var late = await ReglasHotel.CalcularLateCheckOutAsync(_context, reservacion.Id, _politicas);
            if (late.total > 0)
            {
                if (request.CobrarLateCheckOut)
                {
                    _context.CargosAdicionales.Add(new CargosAdicionale
                    {
                        ReservacionId = reservacion.Id,
                        Tipo = "LateCheckOut",
                        Descripcion = $"Salida tardía ({_politicas.PorcentajeLateCheckOut:0.##}% de una noche, después de las {_politicas.HoraCheckOut}:00)",
                        Subtotal = late.subtotal,
                        ImpuestoId = reservacion.ImpuestoId,
                        MontoImpuesto = late.impuesto,
                        Total = late.total,
                        UsuarioId = usuario.UsuarioId.Value,
                        FechaUtc = DateTime.UtcNow
                    });
                    await _context.SaveChangesAsync();
                }
                else
                {
                    ReglasHotel.Auditar(_context, usuario.UsuarioId, "ExonerarLateCheckOut", "Reservaciones", reservacion.Id,
                        $"Exonerado {late.total:N2}. {request.Observaciones}");
                }
            }

            // ---------- 2. Saldo cero ----------
            var cuenta = (await ReglasHotel.CalcularCuentaAsync(_context, reservacion.Id))!;
            if (cuenta.Saldo > 0)
                return Respuesta<CheckOutResultadoDto>.Error(
                    $"La cuenta tiene un saldo pendiente de {cuenta.Saldo:N2}. Registra el pago antes de hacer el check-out.",
                    new List<string>
                    {
                        $"Hospedaje: {cuenta.Hospedaje:N2}",
                        $"Cargos adicionales: {cuenta.CargosAdicionales:N2}",
                        $"Restaurante: {cuenta.ConsumosRestaurante:N2}",
                        $"Pagado: {cuenta.TotalPagado:N2}"
                    });

            // ---------- 3. Cerrar estadía y actualizar estados ----------
            var ahora = DateTime.UtcNow;
            reservacion.Estadia.CheckOutRealUtc = ahora > reservacion.Estadia.CheckInRealUtc.AddSeconds(1)
                ? ahora
                : reservacion.Estadia.CheckInRealUtc.AddSeconds(1);
            reservacion.Estadia.UsuarioCheckOutId = usuario.UsuarioId.Value;

            var motivo = $"Check-out reservación {reservacion.Codigo}" +
                         (string.IsNullOrWhiteSpace(request.Observaciones) ? "" : $". {request.Observaciones.Trim()}");

            await ReglasHotel.CambiarEstadoReservacionAsync(_context, reservacion, "Completada", motivo, usuario.UsuarioId);
            foreach (var rh in reservacion.ReservacionHabitaciones)
                await ReglasHotel.CambiarEstadoHabitacionAsync(_context, rh.Habitacion, "EnLimpieza", motivo, usuario.UsuarioId);

            // ---------- 4. Factura ----------
            var factura = await ConstruirFacturaAsync(reservacion, usuario.UsuarioId.Value);
            _context.Facturas.Add(factura);

            await _context.SaveChangesAsync();
            ReglasHotel.Auditar(_context, usuario.UsuarioId, "CheckOut", "Estadias", reservacion.Estadia.Id,
                $"Reservación {reservacion.Codigo}; Factura {factura.NumeroFactura}; Total {factura.Total:N2}");
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            var facturaDto = (await ObtenerFacturaDtoAsync(f => f.Id == factura.Id)).FirstOrDefault()
                             ?? new FacturaDto { Id = factura.Id, NumeroFactura = factura.NumeroFactura, Total = factura.Total };
            var estadiaDto = await ProyectarEstadias(_context.Estadias.Where(e => e.Id == reservacion.Estadia.Id)).FirstAsync();

            // Correo con la factura (si falla, el check-out igual queda hecho)
            await _email.EnviarAsync(reservacion.Cliente.Email, $"Factura {factura.NumeroFactura}", PlantillasCorreo.FacturaEmitida(facturaDto));

            var mensaje = $"Salida registrada. Factura {factura.NumeroFactura} por {factura.Total:N2}.";
            if (cuenta.Saldo < 0)
                mensaje += $" Atención: el cliente tiene un saldo a favor de {-cuenta.Saldo:N2}.";

            return Respuesta<CheckOutResultadoDto>.Ok(new CheckOutResultadoDto { Estadia = estadiaDto, Factura = facturaDto }, mensaje);
        }

        // ==================================================================
        // CARGOS ADICIONALES
        // ==================================================================

        public async Task<Respuesta<CargoDto>> RegistrarCargoAsync(int reservacionId, RegistrarCargoDto request, UsuarioActualDto usuario, bool puedeAjustar)
        {
            if (usuario.UsuarioId == null)
                return Respuesta<CargoDto>.Prohibido("No se pudo identificar al usuario.");

            var tipo = request.Tipo?.Trim();
            if (tipo != "ServicioAdicional" && tipo != "Ajuste")
                return Respuesta<CargoDto>.Error("El tipo de cargo debe ser 'ServicioAdicional' o 'Ajuste'.");
            if (string.IsNullOrWhiteSpace(request.Descripcion))
                return Respuesta<CargoDto>.Error("La descripción es obligatoria.");

            if (tipo == "Ajuste")
            {
                if (!puedeAjustar)
                    return Respuesta<CargoDto>.Prohibido("Solo un Supervisor o Admin puede autorizar ajustes.");
                if (string.IsNullOrWhiteSpace(request.Justificacion))
                    return Respuesta<CargoDto>.Error("Los ajustes requieren una justificación.");
                if (request.Subtotal == 0)
                    return Respuesta<CargoDto>.Error("El monto del ajuste no puede ser 0.");
            }
            else if (request.Subtotal <= 0)
            {
                return Respuesta<CargoDto>.Error("El monto de un servicio adicional debe ser mayor a 0.");
            }

            var reservacion = await _context.Reservaciones
                .Include(r => r.Estado)
                .Include(r => r.Impuesto)
                .FirstOrDefaultAsync(r => r.Id == reservacionId);

            if (reservacion == null)
                return Respuesta<CargoDto>.NoEncontrado("La reservación no existe.");
            if (reservacion.Estado.Codigo != "EnCurso")
                return Respuesta<CargoDto>.Error("Solo se pueden agregar cargos a una estadía en curso.");

            // Los servicios llevan el mismo impuesto del hospedaje; los ajustes no llevan impuesto
            var subtotal = ReglasHotel.Redondear(request.Subtotal);
            var impuesto = tipo == "ServicioAdicional" ? ReglasHotel.Redondear(subtotal * reservacion.Impuesto.Porcentaje / 100m) : 0m;

            var cargo = new CargosAdicionale
            {
                ReservacionId = reservacion.Id,
                Tipo = tipo,
                Descripcion = request.Descripcion.Trim(),
                Subtotal = subtotal,
                ImpuestoId = tipo == "ServicioAdicional" ? reservacion.ImpuestoId : null,
                MontoImpuesto = impuesto,
                Total = subtotal + impuesto,
                Justificacion = ReglasHotel.Recortar(request.Justificacion, 300),
                UsuarioId = usuario.UsuarioId.Value,
                FechaUtc = DateTime.UtcNow
            };
            _context.CargosAdicionales.Add(cargo);
            await _context.SaveChangesAsync();

            ReglasHotel.Auditar(_context, usuario.UsuarioId, tipo == "Ajuste" ? "RegistrarAjuste" : "RegistrarCargo",
                "CargosAdicionales", cargo.Id, $"Reservación {reservacion.Codigo}; {cargo.Descripcion}; Total {cargo.Total:N2}");
            await _context.SaveChangesAsync();

            var dto = await ProyectarCargos(_context.CargosAdicionales.Where(c => c.Id == cargo.Id)).FirstAsync();
            return Respuesta<CargoDto>.Ok(dto, "Cargo registrado.");
        }

        public async Task<Respuesta<List<CargoDto>>> ListarCargosAsync(int reservacionId, UsuarioActualDto usuario)
        {
            if (!await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId, usuario))
                return Respuesta<List<CargoDto>>.NoEncontrado("La reservación no existe.");

            var cargos = await ProyectarCargos(_context.CargosAdicionales
                    .Where(c => c.ReservacionId == reservacionId)
                    .OrderBy(c => c.FechaUtc))
                .ToListAsync();
            return Respuesta<List<CargoDto>>.Ok(cargos);
        }

        // ==================================================================
        // CONSULTAS
        // ==================================================================

        public async Task<Respuesta<List<EstadiaDto>>> ListarActivasAsync()
        {
            var lista = await ProyectarEstadias(_context.Estadias
                    .Where(e => e.CheckOutRealUtc == null)
                    .OrderBy(e => e.Reservacion.FechaFin))
                .ToListAsync();
            await CompletarSaldosAsync(lista);
            return Respuesta<List<EstadiaDto>>.Ok(lista);
        }

        // Estadías activas del huésped que inició sesión (la app móvil las usa para pedir room service)
        public async Task<Respuesta<List<EstadiaDto>>> ListarMiasAsync(UsuarioActualDto usuario)
        {
            if (usuario.UsuarioId == null)
                return Respuesta<List<EstadiaDto>>.Ok(new List<EstadiaDto>(), "No se pudo identificar al usuario.");

            var clienteId = await _context.Usuarios.AsNoTracking()
                .Where(u => u.Id == usuario.UsuarioId.Value)
                .Select(u => u.ClienteId)
                .FirstOrDefaultAsync();

            if (clienteId == null)
                return Respuesta<List<EstadiaDto>>.Ok(new List<EstadiaDto>(), "Tu usuario aún no tiene un cliente asociado.");

            var lista = await ProyectarEstadias(_context.Estadias
                    .Where(e => e.CheckOutRealUtc == null && e.Reservacion.ClienteId == clienteId.Value)
                    .OrderBy(e => e.CheckInRealUtc))
                .ToListAsync();

            await CompletarSaldosAsync(lista);
            return Respuesta<List<EstadiaDto>>.Ok(lista);
        }

        // Calcula el saldo pendiente actual de cada estadía abierta
        private async Task CompletarSaldosAsync(List<EstadiaDto> estadias)
        {
            foreach (var estadia in estadias.Where(x => x.CheckOutRealUtc == null))
            {
                var cuenta = await ReglasHotel.CalcularCuentaAsync(_context, estadia.ReservacionId);
                if (cuenta == null) continue;

                var late = await ReglasHotel.CalcularLateCheckOutAsync(_context, estadia.ReservacionId, _politicas);
                estadia.SaldoPendiente = Math.Max(0m, cuenta.Saldo + late.total);
            }
        }

        public async Task<Respuesta<EstadiaDto>> ObtenerPorReservacionAsync(int reservacionId, UsuarioActualDto usuario)
        {
            if (!await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId, usuario))
                return Respuesta<EstadiaDto>.NoEncontrado("La reservación no existe.");

            var dto = await ProyectarEstadias(_context.Estadias.Where(e => e.ReservacionId == reservacionId)).FirstOrDefaultAsync();
            return dto == null
                ? Respuesta<EstadiaDto>.NoEncontrado("Esta reservación todavía no tiene check-in.")
                : Respuesta<EstadiaDto>.Ok(dto);
        }

        public async Task<Respuesta<FacturaDto>> ObtenerFacturaAsync(int facturaId, UsuarioActualDto usuario)
        {
            var reservacionId = await _context.Facturas.Where(f => f.Id == facturaId).Select(f => (int?)f.ReservacionId).FirstOrDefaultAsync();
            if (reservacionId == null || !await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId.Value, usuario))
                return Respuesta<FacturaDto>.NoEncontrado("La factura no existe.");

            var factura = (await ObtenerFacturaDtoAsync(f => f.Id == facturaId)).FirstOrDefault();
            if (factura == null)
                return Respuesta<FacturaDto>.NoEncontrado("La factura no existe.");

            return Respuesta<FacturaDto>.Ok(factura);
        }

        public async Task<Respuesta<List<FacturaDto>>> FacturasPorReservacionAsync(int reservacionId, UsuarioActualDto usuario)
        {
            if (!await ReglasHotel.PuedeVerReservacionAsync(_context, reservacionId, usuario))
                return Respuesta<List<FacturaDto>>.NoEncontrado("La reservación no existe.");

            return Respuesta<List<FacturaDto>>.Ok(await ObtenerFacturaDtoAsync(f => f.ReservacionId == reservacionId));
        }

        // ==================================================================
        // AUXILIARES
        // ==================================================================

        // Arma la factura con el detalle: hospedaje por habitación, cargos adicionales y consumos del restaurante
        private async Task<Factura> ConstruirFacturaAsync(Reservacione r, int usuarioId)
        {
            var noches = r.FechaFin.DayNumber - r.FechaInicio.DayNumber;
            var detalle = new List<DetalleFactura>();

            // Hospedaje: el descuento y el impuesto de la reservación se reparten proporcionalmente entre las habitaciones
            var lineas = r.ReservacionHabitaciones.OrderBy(rh => rh.Habitacion.Numero).ToList();
            decimal descuentoAsignado = 0m, impuestoAsignado = 0m;
            for (int i = 0; i < lineas.Count; i++)
            {
                var rh = lineas[i];
                var subtotalLinea = rh.TarifaFinalNoche * noches;
                var esUltima = i == lineas.Count - 1;
                var proporcion = r.Subtotal == 0 ? 0m : subtotalLinea / r.Subtotal;

                var descuento = esUltima ? r.MontoDescuento - descuentoAsignado : ReglasHotel.Redondear(r.MontoDescuento * proporcion);
                var impuesto = esUltima ? r.MontoImpuestos - impuestoAsignado : ReglasHotel.Redondear(r.MontoImpuestos * proporcion);
                descuentoAsignado += descuento;
                impuestoAsignado += impuesto;

                detalle.Add(new DetalleFactura
                {
                    Concepto = $"Hospedaje habitación {rh.Habitacion.Numero} ({rh.Habitacion.TipoHabitacion.Nombre}) {r.FechaInicio:dd/MM} al {r.FechaFin:dd/MM}",
                    Cantidad = noches,
                    PrecioUnitario = rh.TarifaFinalNoche,
                    MontoDescuento = descuento,
                    MontoImpuesto = impuesto,
                    TotalLinea = subtotalLinea - descuento + impuesto
                });
            }

            var cargos = await _context.CargosAdicionales.AsNoTracking()
                .Where(c => c.ReservacionId == r.Id)
                .OrderBy(c => c.FechaUtc)
                .ToListAsync();
            foreach (var c in cargos)
            {
                detalle.Add(new DetalleFactura
                {
                    Concepto = ReglasHotel.Recortar($"{c.Tipo}: {c.Descripcion}", 200)!,
                    Cantidad = 1,
                    PrecioUnitario = c.Subtotal,
                    MontoDescuento = 0m,
                    MontoImpuesto = c.MontoImpuesto,
                    TotalLinea = c.Total
                });
            }

            var pedidos = await _context.PedidosRestaurantes.AsNoTracking()
                .Where(p => p.ReservacionId == r.Id && p.CargoAhabitacion && p.Estado.Codigo != "Cancelado")
                .OrderBy(p => p.FechaPedidoUtc)
                .ToListAsync();
            foreach (var p in pedidos)
            {
                detalle.Add(new DetalleFactura
                {
                    Concepto = $"Restaurante: pedido #{p.Id} ({p.Modalidad}) del {p.FechaPedidoUtc.ToLocalTime():dd/MM HH:mm}",
                    Cantidad = 1,
                    PrecioUnitario = p.Subtotal + p.Recargo,
                    MontoDescuento = p.MontoDescuento,
                    MontoImpuesto = p.MontoImpuestos,
                    TotalLinea = p.Total
                });
            }

            var correlativo = await _context.Facturas.CountAsync() + 1;

            var factura = new Factura
            {
                NumeroFactura = $"FAC-{DateTime.UtcNow:yyyy}-{correlativo:D6}",
                ReservacionId = r.Id,
                ClienteId = r.ClienteId,
                DescuentoId = r.DescuentoId,
                ImpuestoId = r.ImpuestoId,
                Subtotal = detalle.Sum(d => d.Cantidad * d.PrecioUnitario),
                MontoDescuento = detalle.Sum(d => d.MontoDescuento),
                MontoImpuestos = detalle.Sum(d => d.MontoImpuesto),
                Total = detalle.Sum(d => d.TotalLinea),
                UsuarioId = usuarioId,
                FechaEmisionUtc = DateTime.UtcNow
            };
            foreach (var d in detalle)
                factura.DetalleFacturas.Add(d);

            return factura;
        }

        private async Task<List<FacturaDto>> ObtenerFacturaDtoAsync(System.Linq.Expressions.Expression<Func<Factura, bool>> filtro)
        {
            var facturas = await _context.Facturas.AsNoTracking()
                .Include(f => f.Cliente).ThenInclude(c => c.TipoDocumento)
                .Include(f => f.Impuesto)
                .Include(f => f.Descuento)
                .Include(f => f.Reservacion)
                .Include(f => f.Usuario)
                .Include(f => f.DetalleFacturas)
                .AsSplitQuery()
                .Where(filtro)
                .OrderBy(f => f.FechaEmisionUtc)
                .ToListAsync();

            var resultado = new List<FacturaDto>();
            foreach (var f in facturas)
            {
                resultado.Add(new FacturaDto
                {
                    Id = f.Id,
                    NumeroFactura = f.NumeroFactura,
                    ReservacionId = f.ReservacionId,
                    CodigoReservacion = f.Reservacion.Codigo,
                    ClienteId = f.ClienteId,
                    Cliente = $"{f.Cliente.Nombres} {f.Cliente.Apellidos}",
                    DocumentoCliente = $"{f.Cliente.TipoDocumento.Codigo} {f.Cliente.NumeroDocumento}",
                    EmailCliente = f.Cliente.Email,
                    Impuesto = f.Impuesto.Nombre,
                    Descuento = f.Descuento?.Nombre,
                    Subtotal = f.Subtotal,
                    MontoDescuento = f.MontoDescuento,
                    MontoImpuestos = f.MontoImpuestos,
                    Total = f.Total,
                    TotalPagado = await ReglasHotel.PagadoAsync(_context, f.ReservacionId),
                    EmitidaPor = f.Usuario.NombreUsuario,
                    FechaEmisionUtc = f.FechaEmisionUtc,
                    Detalle = f.DetalleFacturas.OrderBy(d => d.Id).Select(d => new DetalleFacturaDto
                    {
                        Concepto = d.Concepto,
                        Cantidad = d.Cantidad,
                        PrecioUnitario = d.PrecioUnitario,
                        MontoDescuento = d.MontoDescuento,
                        MontoImpuesto = d.MontoImpuesto,
                        TotalLinea = d.TotalLinea
                    }).ToList()
                });
            }
            return resultado;
        }

        private static IQueryable<EstadiaDto> ProyectarEstadias(IQueryable<Estadia> query) =>
            query.AsNoTracking().Select(e => new EstadiaDto
            {
                Id = e.Id,
                ReservacionId = e.ReservacionId,
                CodigoReservacion = e.Reservacion.Codigo,
                ClienteId = e.Reservacion.ClienteId,
                Cliente = e.Reservacion.Cliente.Nombres + " " + e.Reservacion.Cliente.Apellidos,
                Habitaciones = e.Reservacion.ReservacionHabitaciones.Select(rh => rh.Habitacion.Numero).ToList(),
                HabitacionesDetalle = e.Reservacion.ReservacionHabitaciones
                    .Select(rh => new HabitacionEstadiaDto { Id = rh.HabitacionId, Numero = rh.Habitacion.Numero })
                    .ToList(),
                FechaSalidaPrevista = e.Reservacion.FechaFin,
                CheckInRealUtc = e.CheckInRealUtc,
                CheckOutRealUtc = e.CheckOutRealUtc,
                UsuarioCheckIn = e.UsuarioCheckIn.NombreUsuario,
                UsuarioCheckOut = e.UsuarioCheckOut != null ? e.UsuarioCheckOut.NombreUsuario : null,
                CodigoAcceso = e.CheckOutRealUtc == null ? e.CodigoAcceso : null,
                EstadoReservacion = e.Reservacion.Estado.Nombre
            });

        private static IQueryable<CargoDto> ProyectarCargos(IQueryable<CargosAdicionale> query) =>
            query.AsNoTracking().Select(c => new CargoDto
            {
                Id = c.Id,
                Tipo = c.Tipo,
                Descripcion = c.Descripcion,
                Subtotal = c.Subtotal,
                MontoImpuesto = c.MontoImpuesto,
                Total = c.Total,
                Justificacion = c.Justificacion,
                Usuario = c.Usuario.NombreUsuario,
                FechaUtc = c.FechaUtc
            });
    }
}
