using System.Data;
using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;

namespace Hotel_LogicaNegocio.Implementaciones
{
    /*
     * CÓMO SE CALCULA EL PRECIO (por habitación y por noche)
     * -------------------------------------------------------
     *  TarifaBase       = Habitacion.PrecioPorNoche
     *  AjusteTemporada  = si la noche cae en una temporada activa:
     *                       Base * PorcentajeAjuste%                 (ej. Alta +25%, Baja -10%)
     *                     + Base * PorcentajeRecargoFinSemana%       (solo noches de viernes y sábado)
     *                     Se guarda el PROMEDIO por noche de la estadía.
     *  CargoHuespedes   = adultos que pasan la CapacidadBaseAdultos del tipo -> CargoPersonaAdicional * 100%
     *                     cada niño / infante                          -> CargoPersonaAdicional * PorcentajeTarifa% de su política de edad
     *  TarifaFinalNoche = TarifaBase + AjusteTemporada + CargoHuespedes
     *
     *  Subtotal   = suma de (TarifaFinalNoche * noches) de todas las habitaciones
     *  Descuento  = % del tipo de cliente (Corporativo 10%, VIP 15%...) + código de descuento (si se envía)
     *  Impuestos  = (Subtotal - Descuento) * % del impuesto configurado (por defecto IVA_16)
     *  Total      = Subtotal - Descuento + Impuestos
     *  Anticipo   = Total * % de anticipo (por defecto 30%)
     */
    public class ReservacionLN : IReservacionLN
    {
        private const string EntidadReservacion = "Reservacion";
        private const string EstadoPendiente = "PendientePago";
        private const string EstadoConfirmada = "Confirmada";
        private const string EstadoCancelada = "Cancelada";
        private const int MaximoNoches = 60;

        private static readonly string[] EstadosHabitacionNoReservables = { "EnMantenimiento", "Bloqueada" };
        private static readonly string[] ReservacionesQueLiberan = { "Cancelada", "Completada" };

        private readonly HotelDbContext _context;
        private readonly IEmailServicio _email;
        private readonly string _codigoImpuesto;
        private readonly decimal _porcentajeAnticipo;

        public ReservacionLN(HotelDbContext context, IConfiguration config, IEmailServicio email)
        {
            _context = context;
            _email = email;
            // Se pueden cambiar en appsettings.json:  "Reservaciones": { "CodigoImpuesto": "IVA_16", "PorcentajeAnticipo": 30 }
            _codigoImpuesto = config["Reservaciones:CodigoImpuesto"] ?? "IVA_16";
            _porcentajeAnticipo = decimal.TryParse(config["Reservaciones:PorcentajeAnticipo"],
                System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var p) ? p : 30m;
        }

        // ==================================================================
        // COTIZAR Y CREAR
        // ==================================================================

        public async Task<Respuesta<CotizacionDto>> CotizarAsync(ReservacionRequestDto request, UsuarioActualDto usuario)
        {
            var calculo = await CalcularAsync(request, usuario);
            if (calculo.Errores.Count > 0)
                return Respuesta<CotizacionDto>.Error("No se pudo cotizar la reservación.", calculo.Errores);

            return Respuesta<CotizacionDto>.Ok(calculo.Cotizacion, "Cotización calculada (no se ha guardado nada).");
        }

        public async Task<Respuesta<ReservacionDetalleDto>> CrearAsync(ReservacionRequestDto request, UsuarioActualDto usuario)
        {
            // Serializable: evita que dos personas reserven la misma habitación al mismo tiempo
            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var calculo = await CalcularAsync(request, usuario);
            if (calculo.Errores.Count > 0)
            {
                return calculo.Errores.Any(e => e.Contains("ya está reservada"))
                    ? Respuesta<ReservacionDetalleDto>.Conflicto("No se pudo crear la reservación.", calculo.Errores)
                    : Respuesta<ReservacionDetalleDto>.Error("No se pudo crear la reservación.", calculo.Errores);
            }

            var estadoPendiente = await ObtenerEstadoReservacionAsync(EstadoPendiente);
            if (estadoPendiente == null)
                return Respuesta<ReservacionDetalleDto>.Error("No se encontró el estado 'PendientePago' en la base de datos.");

            var cot = calculo.Cotizacion;
            var ahora = DateTime.UtcNow;

            var reservacion = new Reservacione
            {
                Codigo = await GenerarCodigoAsync(),
                ClienteId = calculo.Cliente!.Id,
                TipoClienteId = calculo.Cliente.TipoClienteId,
                TemporadaId = calculo.TemporadaId,
                DescuentoId = calculo.DescuentoId,
                ImpuestoId = calculo.ImpuestoId,
                EstadoId = estadoPendiente.Id,
                FechaInicio = cot.FechaInicio,
                FechaFin = cot.FechaFin,
                CantidadAdultos = cot.CantidadAdultos,
                CantidadNinos = cot.CantidadNinos,
                Subtotal = cot.Subtotal,
                MontoDescuento = cot.MontoDescuento,
                MontoImpuestos = cot.MontoImpuestos,
                Total = cot.Total,
                AnticipoRequerido = cot.AnticipoRequerido,
                Observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim(),
                FechaCreacionUtc = ahora
            };

            foreach (var linea in calculo.Lineas)
            {
                var h = linea.Cotizada;
                reservacion.ReservacionHabitaciones.Add(new ReservacionHabitacione
                {
                    HabitacionId = h.HabitacionId,
                    TipoClienteId = calculo.Cliente.TipoClienteId,
                    ClienteResponsableId = calculo.Cliente.Id,
                    TarifaBaseHabitacion = h.TarifaBaseHabitacion,
                    AjusteTemporada = h.AjusteTemporada,
                    CargoHuespedesAdicionales = h.CargoHuespedesAdicionales,
                    TarifaFinalNoche = h.TarifaFinalNoche
                });

                foreach (var huesped in linea.Huespedes)
                {
                    reservacion.HuespedesReservacions.Add(new HuespedesReservacion
                    {
                        HabitacionId = h.HabitacionId,
                        ClienteTitularReferenteId = calculo.Cliente.Id,
                        TipoDocumentoId = huesped.TipoDocumentoId,
                        NumeroDocumento = huesped.NumeroDocumento,
                        Nombres = huesped.Nombres,
                        Apellidos = huesped.Apellidos,
                        FechaNacimiento = huesped.FechaNacimiento,
                        PoliticaEdadId = huesped.PoliticaEdadId,
                        TarifaAplicadaHuesped = huesped.Tarifa
                    });
                }
            }

            reservacion.HistorialReservacions.Add(new HistorialReservacion
            {
                EstadoAnteriorId = null,
                EstadoNuevoId = estadoPendiente.Id,
                UsuarioId = usuario.UsuarioId,
                Motivo = "Reservación creada",
                FechaUtc = ahora
            });

            _context.Reservaciones.Add(reservacion);

            try
            {
                await _context.SaveChangesAsync();
                await transaccion.CommitAsync();
            }
            catch (DbUpdateException)
            {
                return Respuesta<ReservacionDetalleDto>.Conflicto(
                    "No se pudo guardar la reservación. Puede que otra persona haya reservado la misma habitación al mismo tiempo; vuelve a intentarlo.");
            }

            var creada = await ObtenerDetalleAsync(r => r.Id == reservacion.Id);

            // Correo al cliente (si falla, la reservación igual queda creada)
            await _email.EnviarAsync(calculo.Cliente.Email,
                $"Tu reservación {creada!.Codigo}",
                PlantillasCorreo.ReservacionCreada(creada));

            return Respuesta<ReservacionDetalleDto>.Ok(creada,
                $"Reservación {reservacion.Codigo} creada. Queda pendiente de pago (anticipo de {cot.AnticipoRequerido:N2}).");
        }

        // ==================================================================
        // CONSULTAS
        // ==================================================================

        public async Task<Respuesta<Paginado<ReservacionResumenDto>>> ListarAsync(FiltroReservacionesDto filtro, CancellationToken ct = default)
        {
            var query = _context.Reservaciones.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(filtro.Codigo))
                query = query.Where(r => r.Codigo.Contains(filtro.Codigo.Trim()));

            if (filtro.ClienteId.HasValue)
                query = query.Where(r => r.ClienteId == filtro.ClienteId.Value);

            if (!string.IsNullOrWhiteSpace(filtro.CodigoEstado))
                query = query.Where(r => r.Estado.Codigo == filtro.CodigoEstado);

            if (filtro.Desde.HasValue)
                query = query.Where(r => r.FechaFin >= filtro.Desde.Value);

            if (filtro.Hasta.HasValue)
                query = query.Where(r => r.FechaInicio <= filtro.Hasta.Value);

            var total = await query.CountAsync(ct);
            var (p, t) = Paginado<ReservacionResumenDto>.Normalizar(filtro.Pagina, filtro.TamanoPagina);

            var items = await ProyectarResumen(query
                    .OrderByDescending(r => r.FechaInicio)
                    .Skip((p - 1) * t)
                    .Take(t))
                .ToListAsync(ct);

            return Respuesta<Paginado<ReservacionResumenDto>>.Ok(Paginado<ReservacionResumenDto>.Crear(items, p, t, total));
        }

        public async Task<Respuesta<List<ReservacionResumenDto>>> ListarMiasAsync(UsuarioActualDto usuario, CancellationToken ct = default)
        {
            var clienteId = await ObtenerClienteDelUsuarioAsync(usuario.UsuarioId, ct);
            if (clienteId == null)
                return Respuesta<List<ReservacionResumenDto>>.Ok(new List<ReservacionResumenDto>(), "Tu usuario aún no tiene un cliente asociado.");

            var lista = await ProyectarResumen(_context.Reservaciones.AsNoTracking()
                    .Where(r => r.ClienteId == clienteId.Value)
                    .OrderByDescending(r => r.FechaInicio))
                .ToListAsync(ct);

            return Respuesta<List<ReservacionResumenDto>>.Ok(lista);
        }

        public async Task<Respuesta<ReservacionDetalleDto>> ObtenerPorIdAsync(int id, UsuarioActualDto usuario, CancellationToken ct = default)
        {
            var detalle = await ObtenerDetalleAsync(r => r.Id == id, ct);
            return await ValidarAccesoAsync(detalle, usuario, ct);
        }

        public async Task<Respuesta<ReservacionDetalleDto>> ObtenerPorCodigoAsync(string codigo, UsuarioActualDto usuario, CancellationToken ct = default)
        {
            var limpio = (codigo ?? string.Empty).Trim().ToUpperInvariant();
            var detalle = await ObtenerDetalleAsync(r => r.Codigo == limpio, ct);
            return await ValidarAccesoAsync(detalle, usuario, ct);
        }

        // ==================================================================
        // CAMBIOS DE ESTADO
        // ==================================================================

        public async Task<Respuesta<ReservacionDetalleDto>> ConfirmarAsync(int id, CambioEstadoReservacionDto request, UsuarioActualDto usuario)
        {
            // La disponibilidad se vuelve a comprobar dentro de la transacción final de confirmación
            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var reservacion = await _context.Reservaciones
                .Include(r => r.Estado)
                .Include(r => r.ReservacionHabitaciones)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (reservacion == null)
                return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");

            if (reservacion.Estado.Codigo != EstadoPendiente)
                return Respuesta<ReservacionDetalleDto>.Error(
                    $"Solo se pueden confirmar reservaciones pendientes de pago. Esta está '{reservacion.Estado.Nombre}'.");

            // Política de anticipo: debe estar pagado al menos el anticipo requerido
            var pagado = await ReglasHotel.PagadoAsync(_context, id);
            if (pagado < reservacion.AnticipoRequerido)
                return Respuesta<ReservacionDetalleDto>.Error(
                    $"No se puede confirmar: el anticipo requerido es {reservacion.AnticipoRequerido:N2} y se han pagado {pagado:N2}. Registra el pago en /api/Pagos.");

            var ocupadas = await ReglasHotel.HabitacionesOcupadasAsync(_context,
                reservacion.ReservacionHabitaciones.Select(rh => rh.HabitacionId),
                reservacion.FechaInicio, reservacion.FechaFin, excluirReservacionId: id);
            if (ocupadas.Count > 0)
                return Respuesta<ReservacionDetalleDto>.Conflicto(
                    "Una o más habitaciones ya no están disponibles en esas fechas.",
                    ocupadas.Select(n => $"Habitación {n} ocupada.").ToList());

            var respuesta = await CambiarEstadoAsync(reservacion, EstadoConfirmada, request.Motivo ?? "Reservación confirmada", usuario.UsuarioId);
            if (respuesta.Exito)
                await transaccion.CommitAsync();
            return respuesta;
        }

        public async Task<Respuesta<ReservacionDetalleDto>> CancelarAsync(int id, CancelarReservacionDto request, UsuarioActualDto usuario)
        {
            var reservacion = await _context.Reservaciones.Include(r => r.Estado).FirstOrDefaultAsync(r => r.Id == id);
            if (reservacion == null)
                return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");

            // Un huésped solo puede cancelar sus propias reservaciones
            if (!usuario.EsPersonal)
            {
                var clienteId = await ObtenerClienteDelUsuarioAsync(usuario.UsuarioId);
                if (clienteId != reservacion.ClienteId)
                    return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");
            }

            if (reservacion.Estado.Codigo != EstadoPendiente && reservacion.Estado.Codigo != EstadoConfirmada)
                return Respuesta<ReservacionDetalleDto>.Error(
                    $"No se puede cancelar una reservación en estado '{reservacion.Estado.Nombre}'.");

            if (string.IsNullOrWhiteSpace(request.Motivo))
                return Respuesta<ReservacionDetalleDto>.Error("Debes indicar el motivo de la cancelación.");

            reservacion.MotivoCancelacion = request.Motivo.Trim();
            return await CambiarEstadoAsync(reservacion, EstadoCancelada, request.Motivo.Trim(), usuario.UsuarioId);
        }
        // ==================================================================
        // ACTUALIZAR
        // ==================================================================

        public async Task<Respuesta<ReservacionDetalleDto>> ActualizarAsync(int id, ActualizarReservacionDto request, UsuarioActualDto usuario, CancellationToken ct = default)
        {
            var reservacion = await _context.Reservaciones
                .Include(r => r.Estado)
                .Include(r => r.ReservacionHabitaciones)
                .Include(r => r.HuespedesReservacions)
                .FirstOrDefaultAsync(r => r.Id == id, ct);

            if (reservacion == null)
                return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");

            var estadoActual = reservacion.Estado.Codigo;
            if (estadoActual != EstadoPendiente && estadoActual != EstadoConfirmada)
                return Respuesta<ReservacionDetalleDto>.Error(
                    $"No se puede editar una reservación en estado '{reservacion.Estado.Nombre}'.");

            if (!usuario.EsPersonal)
            {
                var clienteId = await ObtenerClienteDelUsuarioAsync(usuario.UsuarioId, ct);
                if (clienteId != reservacion.ClienteId)
                    return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");
            }

            var hoy = DateOnly.FromDateTime(DateTime.Today);
            if (request.FechaFin <= request.FechaInicio)
                return Respuesta<ReservacionDetalleDto>.Error("La fecha de salida debe ser posterior a la fecha de entrada.");
            if (request.FechaInicio < hoy)
                return Respuesta<ReservacionDetalleDto>.Error("La fecha de entrada no puede ser en el pasado.");

            var noches = request.FechaFin.DayNumber - request.FechaInicio.DayNumber;
            if (noches > MaximoNoches)
                return Respuesta<ReservacionDetalleDto>.Error($"Una reservación no puede pasar de {MaximoNoches} noches.");

            var idsHabitacion = request.Habitaciones.Select(h => h.HabitacionId).ToList();
            if (idsHabitacion.Count == 0)
                return Respuesta<ReservacionDetalleDto>.Error("Debes elegir al menos una habitación.");
            if (idsHabitacion.Count != idsHabitacion.Distinct().Count())
                return Respuesta<ReservacionDetalleDto>.Error("Hay habitaciones repetidas en la reservación.");

            var habitaciones = await _context.Habitaciones.AsNoTracking()
                .Include(h => h.TipoHabitacion)
                .Include(h => h.Estado)
                .Where(h => idsHabitacion.Contains(h.Id))
                .ToListAsync(ct);

            foreach (var idFaltante in idsHabitacion.Where(x => habitaciones.All(h => h.Id != x)))
                return Respuesta<ReservacionDetalleDto>.Error($"La habitación con Id {idFaltante} no existe.");

            foreach (var h in habitaciones)
            {
                if (!h.Activo || !h.TipoHabitacion.Activo)
                    return Respuesta<ReservacionDetalleDto>.Error($"La habitación {h.Numero} no está activa.");
                else if (EstadosHabitacionNoReservables.Contains(h.Estado.Codigo))
                    return Respuesta<ReservacionDetalleDto>.Error($"La habitación {h.Numero} está '{h.Estado.Nombre}' y no se puede reservar.");
            }

            var ocupadas = await _context.ReservacionHabitaciones.AsNoTracking()
                .Where(rh => idsHabitacion.Contains(rh.HabitacionId)
                          && rh.ReservacionId != id
                          && rh.Reservacion.FechaInicio < request.FechaFin
                          && request.FechaInicio < rh.Reservacion.FechaFin
                          && !ReservacionesQueLiberan.Contains(rh.Reservacion.Estado.Codigo))
                .Select(rh => rh.Habitacion.Numero)
                .Distinct()
                .ToListAsync(ct);

            if (ocupadas.Count > 0)
                return Respuesta<ReservacionDetalleDto>.Conflicto(
                    "Una o más habitaciones ya no están disponibles en esas fechas.",
                    ocupadas.Select(n => $"Habitación {n} ocupada.").ToList());

            var cotizarRequest = new ReservacionRequestDto
            {
                ClienteId = usuario.EsPersonal ? reservacion.ClienteId : null,
                FechaInicio = request.FechaInicio,
                FechaFin = request.FechaFin,
                TitularSeHospeda = true,
                CodigoDescuento = request.CodigoDescuento,
                Observaciones = request.Observaciones,
                Habitaciones = request.Habitaciones
            };

            var calculo = await CalcularAsync(cotizarRequest, usuario, id, ct);
            if (calculo.Errores.Count > 0)
                return Respuesta<ReservacionDetalleDto>.Error("No se pudo recalcular la reservación.", calculo.Errores);

            var cot = calculo.Cotizacion;

            reservacion.FechaInicio = cot.FechaInicio;
            reservacion.FechaFin = cot.FechaFin;
            reservacion.TipoClienteId = calculo.Cliente!.TipoClienteId;
            reservacion.TemporadaId = calculo.TemporadaId;
            reservacion.DescuentoId = calculo.DescuentoId;
            reservacion.ImpuestoId = calculo.ImpuestoId;
            reservacion.Subtotal = cot.Subtotal;
            reservacion.MontoDescuento = cot.MontoDescuento;
            reservacion.MontoImpuestos = cot.MontoImpuestos;
            reservacion.Total = cot.Total;
            reservacion.AnticipoRequerido = cot.AnticipoRequerido;
            reservacion.Observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim();

            _context.ReservacionHabitaciones.RemoveRange(reservacion.ReservacionHabitaciones);
            _context.HuespedesReservacions.RemoveRange(reservacion.HuespedesReservacions);
            reservacion.ReservacionHabitaciones.Clear();
            reservacion.HuespedesReservacions.Clear();

            foreach (var linea in calculo.Lineas)
            {
                var h = linea.Cotizada;
                reservacion.ReservacionHabitaciones.Add(new ReservacionHabitacione
                {
                    ReservacionId = reservacion.Id,
                    HabitacionId = h.HabitacionId,
                    TipoClienteId = calculo.Cliente.TipoClienteId,
                    ClienteResponsableId = calculo.Cliente.Id,
                    TarifaBaseHabitacion = h.TarifaBaseHabitacion,
                    AjusteTemporada = h.AjusteTemporada,
                    CargoHuespedesAdicionales = h.CargoHuespedesAdicionales,
                    TarifaFinalNoche = h.TarifaFinalNoche
                });

                var requestHab = request.Habitaciones.FirstOrDefault(rh => rh.HabitacionId == h.HabitacionId);
                if (requestHab != null)
                {
                    foreach (var huesped in requestHab.Huespedes)
                    {
                        var docLimpio = ClienteLN.LimpiarDocumento(huesped.NumeroDocumento);
                        var hueCalculado = linea.Huespedes.FirstOrDefault(lh =>
                            lh.NumeroDocumento == docLimpio &&
                            lh.Nombres == huesped.Nombres.Trim() &&
                            lh.Apellidos == huesped.Apellidos.Trim());
                        reservacion.HuespedesReservacions.Add(new HuespedesReservacion
                        {
                            ReservacionId = reservacion.Id,
                            HabitacionId = h.HabitacionId,
                            ClienteTitularReferenteId = calculo.Cliente.Id,
                            TipoDocumentoId = huesped.TipoDocumentoId,
                            NumeroDocumento = docLimpio,
                            Nombres = huesped.Nombres.Trim(),
                            Apellidos = huesped.Apellidos.Trim(),
                            FechaNacimiento = huesped.FechaNacimiento,
                            PoliticaEdadId = hueCalculado?.PoliticaEdadId ?? 0,
                            TarifaAplicadaHuesped = hueCalculado?.Tarifa ?? 0m
                        });
                    }
                }
            }

            reservacion.HistorialReservacions.Add(new HistorialReservacion
            {
                ReservacionId = reservacion.Id,
                EstadoAnteriorId = reservacion.EstadoId,
                EstadoNuevoId = reservacion.EstadoId,
                UsuarioId = usuario.UsuarioId,
                Motivo = "Reservación actualizada",
                FechaUtc = DateTime.UtcNow
            });

            ReglasHotel.Auditar(_context, usuario.UsuarioId, "ActualizarReservacion", "Reservaciones", reservacion.Id,
                $"Fechas {reservacion.FechaInicio:yyyy-MM-dd} a {reservacion.FechaFin:yyyy-MM-dd}; Total {reservacion.Total:N2}");

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Respuesta<ReservacionDetalleDto>.Conflicto("Otra persona modificó esta reservación al mismo tiempo. Vuelve a intentarlo.");
            }
            catch (DbUpdateException)
            {
                return Respuesta<ReservacionDetalleDto>.Error("No se pudo guardar la actualización de la reservación.");
            }

            var actualizada = await ObtenerDetalleAsync(r => r.Id == reservacion.Id, ct);
            if (actualizada == null)
                return Respuesta<ReservacionDetalleDto>.Error("La reservación actualizada no se pudo recuperar.");
            return Respuesta<ReservacionDetalleDto>.Ok(actualizada!,
                $"Reservación actualizada. Total: {reservacion.Total:N2}.");
        }

        // ==================================================================
        // CÁLCULO (lo usan Cotizar y Crear)
        // ==================================================================

        private class HuespedCalculado
        {
            public int TipoDocumentoId { get; set; }
            public string NumeroDocumento { get; set; } = string.Empty;
            public string Nombres { get; set; } = string.Empty;
            public string Apellidos { get; set; } = string.Empty;
            public DateOnly FechaNacimiento { get; set; }
            public int Edad { get; set; }
            public int PoliticaEdadId { get; set; }
            public string Categoria { get; set; } = string.Empty;
            public decimal PorcentajeTarifa { get; set; }
            public bool EsAdulto { get; set; }
            public decimal Tarifa { get; set; }
        }

        private class LineaCalculada
        {
            public HabitacionCotizadaDto Cotizada { get; set; } = new();
            public List<HuespedCalculado> Huespedes { get; set; } = new();
        }

        private class ResultadoCalculo
        {
            public List<string> Errores { get; } = new();
            public CotizacionDto Cotizacion { get; set; } = new();
            public Cliente? Cliente { get; set; }
            public int? TemporadaId { get; set; }
            public int? DescuentoId { get; set; }
            public int ImpuestoId { get; set; }
            public List<LineaCalculada> Lineas { get; } = new();
        }

        private async Task<ResultadoCalculo> CalcularAsync(ReservacionRequestDto request, UsuarioActualDto usuario, int? excluirReservacionId = null, CancellationToken ct = default)
        {
            var res = new ResultadoCalculo();
            var hoy = DateOnly.FromDateTime(DateTime.Today);

            // ---------- 1. Cliente titular ----------
            int? clienteId = usuario.EsPersonal
                ? request.ClienteId
                : await ObtenerClienteDelUsuarioAsync(usuario.UsuarioId, ct);

            if (clienteId == null)
            {
                res.Errores.Add(usuario.EsPersonal
                    ? "Debes indicar el ClienteId titular de la reservación."
                    : "Tu usuario no tiene un cliente asociado.");
                return res;
            }

            res.Cliente = await _context.Clientes.AsNoTracking()
                .Include(c => c.TipoCliente)
                .FirstOrDefaultAsync(c => c.Id == clienteId.Value, ct);

            if (res.Cliente == null || !res.Cliente.Activo)
            {
                res.Errores.Add("El cliente no existe o está inactivo.");
                return res;
            }

            // ---------- 2. Fechas ----------
            if (request.FechaFin <= request.FechaInicio)
                res.Errores.Add("La fecha de salida debe ser posterior a la fecha de entrada.");
            if (request.FechaInicio < hoy)
                res.Errores.Add("La fecha de entrada no puede ser en el pasado.");

            var noches = request.FechaFin.DayNumber - request.FechaInicio.DayNumber;
            if (noches > MaximoNoches)
                res.Errores.Add($"Una reservación no puede pasar de {MaximoNoches} noches.");

            // ---------- 3. Habitaciones ----------
            if (request.Habitaciones.Count == 0)
                res.Errores.Add("Debes elegir al menos una habitación.");

            var idsHabitacion = request.Habitaciones.Select(h => h.HabitacionId).ToList();
            if (idsHabitacion.Count != idsHabitacion.Distinct().Count())
                res.Errores.Add("Hay habitaciones repetidas en la reservación.");

            if (res.Errores.Count > 0)
                return res;

            var habitaciones = await _context.Habitaciones.AsNoTracking()
                .Include(h => h.TipoHabitacion)
                .Include(h => h.Estado)
                .Where(h => idsHabitacion.Contains(h.Id))
                .ToListAsync(ct);

            foreach (var idFaltante in idsHabitacion.Where(x => habitaciones.All(h => h.Id != x)))
                res.Errores.Add($"La habitación con Id {idFaltante} no existe.");

            foreach (var h in habitaciones)
            {
                if (!h.Activo || !h.TipoHabitacion.Activo)
                    res.Errores.Add($"La habitación {h.Numero} no está activa.");
                else if (EstadosHabitacionNoReservables.Contains(h.Estado.Codigo))
                    res.Errores.Add($"La habitación {h.Numero} está '{h.Estado.Nombre}' y no se puede reservar.");
            }

            var ocupadas = await _context.ReservacionHabitaciones.AsNoTracking()
                .Where(rh => idsHabitacion.Contains(rh.HabitacionId)
                          && (excluirReservacionId == null || rh.ReservacionId != excluirReservacionId.Value)
                          && rh.Reservacion.FechaInicio < request.FechaFin
                          && request.FechaInicio < rh.Reservacion.FechaFin
                          && !ReservacionesQueLiberan.Contains(rh.Reservacion.Estado.Codigo))
                .Select(rh => rh.Habitacion.Numero)
                .Distinct()
                .ToListAsync(ct);

            foreach (var numero in ocupadas)
                res.Errores.Add($"La habitación {numero} ya está reservada en esas fechas.");

            if (res.Errores.Count > 0)
                return res;

            // ---------- 4. Huéspedes ----------
            var tiposDocumento = await _context.TiposDocumentos.AsNoTracking().Where(t => t.Activo).ToListAsync(ct);
            var politicas = await _context.PoliticasEdads.AsNoTracking().Where(p => p.Activo).ToListAsync(ct);

            var huespedesPorHabitacion = request.Habitaciones
                .Select(h => h.Huespedes.Select(x => new HuespedRequestDto
                {
                    TipoDocumentoId = x.TipoDocumentoId,
                    NumeroDocumento = ClienteLN.LimpiarDocumento(x.NumeroDocumento),
                    Nombres = (x.Nombres ?? string.Empty).Trim(),
                    Apellidos = (x.Apellidos ?? string.Empty).Trim(),
                    FechaNacimiento = x.FechaNacimiento
                }).ToList())
                .ToList();

            // El titular se agrega a la primera habitación si no viene ya en la lista
            if (request.TitularSeHospeda)
            {
                var c = res.Cliente;
                var yaViene = huespedesPorHabitacion.Any(lista => lista.Any(x =>
                    x.TipoDocumentoId == c.TipoDocumentoId && x.NumeroDocumento == c.NumeroDocumento));

                if (!yaViene)
                {
                    huespedesPorHabitacion[0].Insert(0, new HuespedRequestDto
                    {
                        TipoDocumentoId = c.TipoDocumentoId,
                        NumeroDocumento = c.NumeroDocumento,
                        Nombres = c.Nombres,
                        Apellidos = c.Apellidos,
                        FechaNacimiento = c.FechaNacimiento
                    });
                }
            }

            var documentosVistos = new HashSet<string>();
            foreach (var lista in huespedesPorHabitacion)
            {
                foreach (var x in lista)
                {
                    var nombre = $"{x.Nombres} {x.Apellidos}".Trim();
                    var tipoDoc = tiposDocumento.FirstOrDefault(t => t.Id == x.TipoDocumentoId);

                    if (string.IsNullOrWhiteSpace(x.Nombres) || string.IsNullOrWhiteSpace(x.Apellidos))
                        res.Errores.Add("Todos los huéspedes deben tener nombres y apellidos.");
                    if (tipoDoc == null)
                        res.Errores.Add($"Huésped {nombre}: el tipo de documento no existe.");
                    else if (x.NumeroDocumento.Length < tipoDoc.LongitudMinima || x.NumeroDocumento.Length > tipoDoc.LongitudMaxima)
                        res.Errores.Add($"Huésped {nombre}: el {tipoDoc.Nombre} debe tener entre {tipoDoc.LongitudMinima} y {tipoDoc.LongitudMaxima} caracteres.");
                    if (x.FechaNacimiento > hoy)
                        res.Errores.Add($"Huésped {nombre}: la fecha de nacimiento no puede ser futura.");
                    if (!documentosVistos.Add($"{x.TipoDocumentoId}|{x.NumeroDocumento}"))
                        res.Errores.Add($"El documento {x.NumeroDocumento} está repetido entre los huéspedes.");
                }
            }

            if (res.Errores.Count > 0)
                return res;

            // ---------- 5. Temporadas que tocan las fechas ----------
            var ultimaNoche = request.FechaFin.AddDays(-1);
            var temporadas = await _context.Temporadas.AsNoTracking()
                .Where(t => t.Activo && t.FechaInicio <= ultimaNoche && t.FechaFin >= request.FechaInicio)
                .OrderBy(t => t.FechaInicio)
                .ToListAsync(ct);

            var nochesPorTemporada = new Dictionary<int, int>();

            // ---------- 6. Precio por habitación ----------
            for (int i = 0; i < request.Habitaciones.Count; i++)
            {
                var hab = habitaciones.First(h => h.Id == request.Habitaciones[i].HabitacionId);
                var tipo = hab.TipoHabitacion;
                var linea = new LineaCalculada();

                foreach (var x in huespedesPorHabitacion[i])
                {
                    var edad = ClienteLN.CalcularEdad(x.FechaNacimiento, request.FechaInicio);
                    var politica = politicas.FirstOrDefault(p => edad >= p.EdadMinima && edad <= p.EdadMaxima);
                    if (politica == null)
                    {
                        res.Errores.Add($"No hay una política de edad para un huésped de {edad} años.");
                        continue;
                    }

                    linea.Huespedes.Add(new HuespedCalculado
                    {
                        TipoDocumentoId = x.TipoDocumentoId,
                        NumeroDocumento = x.NumeroDocumento,
                        Nombres = x.Nombres,
                        Apellidos = x.Apellidos,
                        FechaNacimiento = x.FechaNacimiento,
                        Edad = edad,
                        PoliticaEdadId = politica.Id,
                        Categoria = politica.Categoria,
                        PorcentajeTarifa = politica.PorcentajeTarifa,
                        EsAdulto = politica.Categoria.Equals("Adulto", StringComparison.OrdinalIgnoreCase)
                    });
                }

                var adultos = linea.Huespedes.Where(x => x.EsAdulto).ToList();
                var menores = linea.Huespedes.Where(x => !x.EsAdulto).ToList();

                if (adultos.Count == 0)
                    res.Errores.Add($"La habitación {hab.Numero} necesita al menos un adulto.");
                if (adultos.Count > tipo.CapacidadMaximaAdultos)
                    res.Errores.Add($"La habitación {hab.Numero} ({tipo.Nombre}) admite máximo {tipo.CapacidadMaximaAdultos} adulto(s) y se enviaron {adultos.Count}.");
                if (menores.Count > tipo.CapacidadMaximaNinos)
                    res.Errores.Add($"La habitación {hab.Numero} ({tipo.Nombre}) admite máximo {tipo.CapacidadMaximaNinos} niño(s) y se enviaron {menores.Count}.");

                // Cargo por huéspedes: los primeros adultos (hasta la capacidad base) ya están incluidos
                for (int a = 0; a < adultos.Count; a++)
                    adultos[a].Tarifa = a < tipo.CapacidadBaseAdultos ? 0m : Redondear(tipo.CargoPersonaAdicional);
                foreach (var m in menores)
                    m.Tarifa = Redondear(tipo.CargoPersonaAdicional * m.PorcentajeTarifa / 100m);

                // Ajuste de temporada noche por noche
                var tarifaBase = hab.PrecioPorNoche;
                decimal ajusteTotal = 0m;
                for (var noche = request.FechaInicio; noche < request.FechaFin; noche = noche.AddDays(1))
                {
                    var temporada = temporadas.FirstOrDefault(t => noche >= t.FechaInicio && noche <= t.FechaFin);
                    if (temporada == null) continue;

                    ajusteTotal += tarifaBase * temporada.PorcentajeAjuste / 100m;
                    if (noche.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday)
                        ajusteTotal += tarifaBase * temporada.PorcentajeRecargoFinSemana / 100m;

                    if (i == 0)
                        nochesPorTemporada[temporada.Id] = nochesPorTemporada.GetValueOrDefault(temporada.Id) + 1;
                }

                var ajustePromedio = Redondear(ajusteTotal / noches);
                var cargoHuespedes = linea.Huespedes.Sum(x => x.Tarifa);
                var tarifaFinal = tarifaBase + ajustePromedio + cargoHuespedes;

                linea.Cotizada = new HabitacionCotizadaDto
                {
                    HabitacionId = hab.Id,
                    Numero = hab.Numero,
                    TipoHabitacion = tipo.Nombre,
                    TarifaBaseHabitacion = tarifaBase,
                    AjusteTemporada = ajustePromedio,
                    CargoHuespedesAdicionales = cargoHuespedes,
                    TarifaFinalNoche = tarifaFinal,
                    TotalEstadia = tarifaFinal * noches,
                    Huespedes = linea.Huespedes.Select(x => new HuespedCotizadoDto
                    {
                        NombreCompleto = $"{x.Nombres} {x.Apellidos}",
                        NumeroDocumento = x.NumeroDocumento,
                        Edad = x.Edad,
                        Categoria = x.Categoria,
                        TarifaAplicadaHuesped = x.Tarifa
                    }).ToList()
                };

                res.Lineas.Add(linea);
            }

            if (res.Errores.Count > 0)
                return res;

            // ---------- 7. Descuentos ----------
            var subtotal = res.Lineas.Sum(l => l.Cotizada.TotalEstadia);
            var descuentoTipoCliente = Redondear(subtotal * res.Cliente.TipoCliente.PorcentajeDescuentoDefault / 100m);
            decimal descuentoCodigo = 0m;
            string? nombreDescuento = null;

            if (!string.IsNullOrWhiteSpace(request.CodigoDescuento))
            {
                var codigo = request.CodigoDescuento.Trim().ToUpperInvariant();
                var descuento = await _context.Descuentos.AsNoTracking().FirstOrDefaultAsync(d => d.Codigo == codigo, ct);

                if (descuento == null || !descuento.Activo)
                    res.Errores.Add($"El código de descuento '{codigo}' no existe.");
                else if (!descuento.AplicaHospedaje)
                    res.Errores.Add($"El código '{codigo}' no aplica para hospedaje.");
                else if (hoy < descuento.FechaInicio || hoy > descuento.FechaFin)
                    res.Errores.Add($"El código '{codigo}' no está vigente (válido del {descuento.FechaInicio:dd/MM/yyyy} al {descuento.FechaFin:dd/MM/yyyy}).");
                else
                {
                    var baseDescuento = subtotal - descuentoTipoCliente;
                    descuentoCodigo = descuento.TipoValor == "MontoFijo"
                        ? Math.Min(descuento.Valor, baseDescuento)
                        : Redondear(baseDescuento * descuento.Valor / 100m);
                    res.DescuentoId = descuento.Id;
                    nombreDescuento = descuento.Nombre;
                }
            }

            // ---------- 8. Impuesto ----------
            var impuesto = await _context.Impuestos.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Codigo == _codigoImpuesto && x.Activo && x.AplicaHospedaje, ct);
            if (impuesto == null)
                res.Errores.Add($"No se encontró el impuesto '{_codigoImpuesto}' para hospedaje.");

            if (res.Errores.Count > 0)
                return res;

            res.ImpuestoId = impuesto!.Id;
            res.TemporadaId = nochesPorTemporada.Count == 0
                ? null
                : nochesPorTemporada.OrderByDescending(kv => kv.Value).First().Key;

            var montoDescuento = descuentoTipoCliente + descuentoCodigo;
            var montoImpuestos = Redondear((subtotal - montoDescuento) * impuesto.Porcentaje / 100m);
            var total = subtotal - montoDescuento + montoImpuestos;

            res.Cotizacion = new CotizacionDto
            {
                FechaInicio = request.FechaInicio,
                FechaFin = request.FechaFin,
                Noches = noches,
                CantidadAdultos = res.Lineas.Sum(l => l.Huespedes.Count(x => x.EsAdulto)),
                CantidadNinos = res.Lineas.Sum(l => l.Huespedes.Count(x => !x.EsAdulto)),
                Temporada = temporadas.FirstOrDefault(t => t.Id == res.TemporadaId)?.Nombre,
                TipoCliente = res.Cliente.TipoCliente.Nombre,
                Descuento = nombreDescuento,
                Impuesto = impuesto.Nombre,
                Subtotal = subtotal,
                DescuentoTipoCliente = descuentoTipoCliente,
                DescuentoCodigo = descuentoCodigo,
                MontoDescuento = montoDescuento,
                MontoImpuestos = montoImpuestos,
                Total = total,
                AnticipoRequerido = Redondear(total * _porcentajeAnticipo / 100m),
                Habitaciones = res.Lineas.Select(l => l.Cotizada).ToList()
            };

            return res;
        }

        // ==================================================================
        // AUXILIARES
        // ==================================================================

        private static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

        private Task<Estado?> ObtenerEstadoReservacionAsync(string codigo, CancellationToken ct = default) =>
            _context.Estados.FirstOrDefaultAsync(e => e.Entidad == EntidadReservacion && e.Codigo == codigo, ct);

        private async Task<int?> ObtenerClienteDelUsuarioAsync(int? usuarioId, CancellationToken ct = default)
        {
            if (usuarioId == null) return null;
            return await _context.Usuarios
                .Where(u => u.Id == usuarioId.Value)
                .Select(u => u.ClienteId)
                .FirstOrDefaultAsync(ct);
        }

        // Código legible con prefijo y correlativo: HOT-2026-12-00001 (usa la secuencia SeqReservacion de la BD)
        private async Task<string> GenerarCodigoAsync(CancellationToken ct = default)
        {
            // NEXT VALUE FOR no está permitido dentro de subqueries, por lo que se ejecuta
            // directamente con DbCommand.ExecuteScalarAsync en lugar de SqlQueryRaw.
            var connection = _context.Database.GetDbConnection();
            var connectionWasOpen = connection.State == ConnectionState.Open;
            if (!connectionWasOpen)
                await connection.OpenAsync(ct);

            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT NEXT VALUE FOR SeqReservacion AS [Value]";
                command.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
                var resultado = await command.ExecuteScalarAsync(ct);
                var correlativo = Convert.ToInt32(resultado);
                return $"HOT-{DateTime.UtcNow:yyyy}-{DateTime.UtcNow:MM}-{correlativo:D5}";
            }
            finally
            {
                if (!connectionWasOpen)
                    connection.Close();
            }
        }

        private async Task<Respuesta<ReservacionDetalleDto>> CambiarEstadoAsync(
            Reservacione reservacion, string codigoNuevo, string motivo, int? usuarioId, CancellationToken ct = default)
        {
            var nuevo = await ObtenerEstadoReservacionAsync(codigoNuevo, ct);
            if (nuevo == null)
                return Respuesta<ReservacionDetalleDto>.Error($"No se encontró el estado '{codigoNuevo}' en la base de datos.");

            _context.HistorialReservacions.Add(new HistorialReservacion
            {
                ReservacionId = reservacion.Id,
                EstadoAnteriorId = reservacion.EstadoId,
                EstadoNuevoId = nuevo.Id,
                UsuarioId = usuarioId,
                Motivo = motivo,
                FechaUtc = DateTime.UtcNow
            });

            reservacion.EstadoId = nuevo.Id;

            try
            {
                await _context.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Respuesta<ReservacionDetalleDto>.Conflicto("Otra persona modificó esta reservación al mismo tiempo. Vuelve a intentarlo.");
            }

            var detalle = await ObtenerDetalleAsync(r => r.Id == reservacion.Id, ct);
            return Respuesta<ReservacionDetalleDto>.Ok(detalle!, $"Reservación {reservacion.Codigo}: {nuevo.Nombre}.");
        }

        private async Task<Respuesta<ReservacionDetalleDto>> ValidarAccesoAsync(ReservacionDetalleDto? detalle, UsuarioActualDto usuario, CancellationToken ct = default)
        {
            if (detalle == null)
                return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");

            if (!usuario.EsPersonal)
            {
                var clienteId = await ObtenerClienteDelUsuarioAsync(usuario.UsuarioId, ct);
                if (clienteId != detalle.ClienteId)
                    return Respuesta<ReservacionDetalleDto>.NoEncontrado("La reservación no existe.");
            }

            return Respuesta<ReservacionDetalleDto>.Ok(detalle);
        }

        private static IQueryable<ReservacionResumenDto> ProyectarResumen(IQueryable<Reservacione> query) =>
            query.Select(r => new ReservacionResumenDto
            {
                Id = r.Id,
                Codigo = r.Codigo,
                ClienteId = r.ClienteId,
                Cliente = r.Cliente.Nombres + " " + r.Cliente.Apellidos,
                FechaInicio = r.FechaInicio,
                FechaFin = r.FechaFin,
                CantidadAdultos = r.CantidadAdultos,
                CantidadNinos = r.CantidadNinos,
                Habitaciones = r.ReservacionHabitaciones.Select(rh => rh.Habitacion.Numero).ToList(),
                EstadoCodigo = r.Estado.Codigo,
                Estado = r.Estado.Nombre,
                Total = r.Total,
                FechaCreacionUtc = r.FechaCreacionUtc
            });

        private async Task<ReservacionDetalleDto?> ObtenerDetalleAsync(System.Linq.Expressions.Expression<Func<Reservacione, bool>> filtro, CancellationToken ct = default)
        {
            var r = await _context.Reservaciones.AsNoTracking()
                .Include(x => x.Cliente)
                .Include(x => x.TipoCliente)
                .Include(x => x.Temporada)
                .Include(x => x.Descuento)
                .Include(x => x.Impuesto)
                .Include(x => x.Estado)
                .Include(x => x.ReservacionHabitaciones).ThenInclude(rh => rh.Habitacion).ThenInclude(h => h.TipoHabitacion)
                .Include(x => x.HuespedesReservacions).ThenInclude(hr => hr.PoliticaEdad)
                .Include(x => x.HistorialReservacions).ThenInclude(h => h.EstadoAnterior)
                .Include(x => x.HistorialReservacions).ThenInclude(h => h.EstadoNuevo)
                .Include(x => x.HistorialReservacions).ThenInclude(h => h.Usuario)
                .AsSplitQuery()
                .FirstOrDefaultAsync(filtro, ct);

            if (r == null) return null;

            var noches = r.FechaFin.DayNumber - r.FechaInicio.DayNumber;

            return new ReservacionDetalleDto
            {
                Id = r.Id,
                Codigo = r.Codigo,
                ClienteId = r.ClienteId,
                Cliente = $"{r.Cliente.Nombres} {r.Cliente.Apellidos}",
                FechaInicio = r.FechaInicio,
                FechaFin = r.FechaFin,
                CantidadAdultos = r.CantidadAdultos,
                CantidadNinos = r.CantidadNinos,
                Habitaciones = r.ReservacionHabitaciones.Select(rh => rh.Habitacion.Numero).ToList(),
                EstadoCodigo = r.Estado.Codigo,
                Estado = r.Estado.Nombre,
                Total = r.Total,
                FechaCreacionUtc = r.FechaCreacionUtc,
                TipoCliente = r.TipoCliente.Nombre,
                Temporada = r.Temporada?.Nombre,
                Descuento = r.Descuento?.Nombre,
                Impuesto = r.Impuesto.Nombre,
                Subtotal = r.Subtotal,
                MontoDescuento = r.MontoDescuento,
                MontoImpuestos = r.MontoImpuestos,
                AnticipoRequerido = r.AnticipoRequerido,
                Observaciones = r.Observaciones,
                MotivoCancelacion = r.MotivoCancelacion,
                DetalleHabitaciones = r.ReservacionHabitaciones.Select(rh => new HabitacionCotizadaDto
                {
                    HabitacionId = rh.HabitacionId,
                    Numero = rh.Habitacion.Numero,
                    TipoHabitacion = rh.Habitacion.TipoHabitacion.Nombre,
                    TarifaBaseHabitacion = rh.TarifaBaseHabitacion,
                    AjusteTemporada = rh.AjusteTemporada,
                    CargoHuespedesAdicionales = rh.CargoHuespedesAdicionales,
                    TarifaFinalNoche = rh.TarifaFinalNoche,
                    TotalEstadia = rh.TarifaFinalNoche * noches,
                    Huespedes = r.HuespedesReservacions
                        .Where(hr => hr.HabitacionId == rh.HabitacionId)
                        .Select(hr => new HuespedCotizadoDto
                        {
                            NombreCompleto = $"{hr.Nombres} {hr.Apellidos}",
                            NumeroDocumento = hr.NumeroDocumento,
                            Edad = ClienteLN.CalcularEdad(hr.FechaNacimiento, r.FechaInicio),
                            Categoria = hr.PoliticaEdad.Categoria,
                            TarifaAplicadaHuesped = hr.TarifaAplicadaHuesped
                        }).ToList()
                }).ToList(),
                Historial = r.HistorialReservacions
                    .OrderBy(h => h.FechaUtc).ThenBy(h => h.Id)
                    .Select(h => new HistorialReservacionDto
                    {
                        EstadoAnterior = h.EstadoAnterior?.Nombre,
                        EstadoNuevo = h.EstadoNuevo.Nombre,
                        Usuario = h.Usuario?.NombreUsuario,
                        Motivo = h.Motivo,
                        FechaUtc = h.FechaUtc
                    }).ToList()
            };
        }
    }
}
