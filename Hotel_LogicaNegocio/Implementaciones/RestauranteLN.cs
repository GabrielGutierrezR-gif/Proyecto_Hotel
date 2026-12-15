using Hotel_AccesoDatos;
using Hotel_AccesoDatos.Contexto;
using Hotel_Dominio.DTOs;
using Hotel_Dominio.Interfaces;
using Hotel_Utilitarios;
using Microsoft.EntityFrameworkCore;

namespace Hotel_LogicaNegocio.Implementaciones
{
    /*
     * RESTAURANTE / BAR / ROOM SERVICE
     *  - Modalidades: RoomService (a la habitación), Mesa y Piscina.
     *  - Cargo a la habitación: SOLO si el cliente tiene una estadía activa (reservación En Curso).
     *    El pedido se suma a la cuenta y se cobra en el check-out (ya lo incluye la factura).
     *  - RoomService exige habitación con estadía activa y lleva recargo (PoliticasHotel.PorcentajeRecargoRoomService).
     *  - Precios: se toman SIEMPRE de la base de datos, nunca del frontend.
     *  - Flujo de estados:
     *      Pendiente -> Confirmado -> EnPreparacion -> Listo -> EnCamino (solo RoomService) -> Entregado
     *      Pendiente / Confirmado -> Cancelado
     */
    public class RestauranteLN : IRestauranteLN
    {
        private static readonly string[] Modalidades = { "RoomService", "Mesa", "Piscina" };
        private static readonly string[] EstadosActivosCocina = { "Pendiente", "Confirmado", "EnPreparacion", "Listo", "EnCamino" };
        private static readonly string[] EstadosCocina = { "Confirmado", "EnPreparacion", "Listo" };

        // Transiciones permitidas: estado actual -> estados siguientes
        private static readonly Dictionary<string, string[]> Transiciones = new()
        {
            ["Pendiente"] = new[] { "Confirmado", "Cancelado" },
            ["Confirmado"] = new[] { "EnPreparacion", "Cancelado" },
            ["EnPreparacion"] = new[] { "Listo" },
            ["Listo"] = new[] { "EnCamino", "Entregado" },
            ["EnCamino"] = new[] { "Entregado" },
            ["Entregado"] = Array.Empty<string>(),
            ["Cancelado"] = Array.Empty<string>()
        };

        private readonly HotelDbContext _context;
        private readonly PoliticasHotel _politicas;

        public RestauranteLN(HotelDbContext context, PoliticasHotel politicas)
        {
            _context = context;
            _politicas = politicas;
        }

        // ==================================================================
        // MENÚ
        // ==================================================================

        public async Task<Respuesta<List<CategoriaMenuDto>>> ObtenerMenuAsync(bool soloDisponibles)
        {
            var categorias = await _context.CategoriasPlatillos.AsNoTracking()
                .Where(c => !soloDisponibles || c.Activo)
                .OrderBy(c => c.Id)
                .Select(c => new CategoriaMenuDto
                {
                    Id = c.Id,
                    Nombre = c.Nombre,
                    Activo = c.Activo,
                    Platillos = c.Platillos
                        .Where(p => !soloDisponibles || (p.Activo && p.Disponible))
                        .OrderBy(p => p.Nombre)
                        .Select(p => new PlatilloDto
                        {
                            Id = p.Id,
                            CategoriaId = p.CategoriaId,
                            Categoria = c.Nombre,
                            Nombre = p.Nombre,
                            Descripcion = p.Descripcion,
                            Precio = p.Precio,
                            TiempoPreparacionMin = p.TiempoPreparacionMin,
                            ImagenUrl = p.ImagenUrl,
                            Disponible = p.Disponible,
                            Activo = p.Activo
                        }).ToList()
                })
                .ToListAsync();

            if (soloDisponibles)
                categorias = categorias.Where(c => c.Platillos.Count > 0).ToList();

            return Respuesta<List<CategoriaMenuDto>>.Ok(categorias);
        }

        public async Task<Respuesta<PlatilloDto>> ObtenerPlatilloAsync(int id)
        {
            var dto = await ProyectarPlatillos(_context.Platillos.Where(p => p.Id == id)).FirstOrDefaultAsync();
            return dto == null
                ? Respuesta<PlatilloDto>.NoEncontrado("El platillo no existe.")
                : Respuesta<PlatilloDto>.Ok(dto);
        }

        public async Task<Respuesta<PlatilloDto>> CrearPlatilloAsync(GuardarPlatilloDto request, int? usuarioId)
        {
            var error = await ValidarPlatilloAsync(request, null);
            if (error != null) return error;

            var platillo = new Platillo();
            CopiarPlatillo(request, platillo);
            _context.Platillos.Add(platillo);
            await _context.SaveChangesAsync();

            ReglasHotel.Auditar(_context, usuarioId, "CrearPlatillo", "Platillos", platillo.Id, $"{platillo.Nombre} {platillo.Precio:N2}");
            await _context.SaveChangesAsync();

            var dto = await ObtenerPlatilloAsync(platillo.Id);
            dto.Mensaje = "Platillo creado.";
            return dto;
        }

        public async Task<Respuesta<PlatilloDto>> EditarPlatilloAsync(int id, GuardarPlatilloDto request, int? usuarioId)
        {
            var platillo = await _context.Platillos.FirstOrDefaultAsync(p => p.Id == id);
            if (platillo == null)
                return Respuesta<PlatilloDto>.NoEncontrado("El platillo no existe.");

            var error = await ValidarPlatilloAsync(request, id);
            if (error != null) return error;

            var precioAnterior = platillo.Precio;
            CopiarPlatillo(request, platillo);

            // Cambiar el precio no afecta pedidos ya hechos: cada detalle guarda su PrecioUnitario
            ReglasHotel.Auditar(_context, usuarioId, "EditarPlatillo", "Platillos", id,
                precioAnterior != platillo.Precio ? $"Precio {precioAnterior:N2} -> {platillo.Precio:N2}" : null);
            await _context.SaveChangesAsync();

            var dto = await ObtenerPlatilloAsync(id);
            dto.Mensaje = "Platillo actualizado.";
            return dto;
        }

        public async Task<Respuesta<PlatilloDto>> CambiarDisponibilidadAsync(int id, bool disponible, int? usuarioId)
        {
            var platillo = await _context.Platillos.FirstOrDefaultAsync(p => p.Id == id);
            if (platillo == null)
                return Respuesta<PlatilloDto>.NoEncontrado("El platillo no existe.");

            platillo.Disponible = disponible;
            ReglasHotel.Auditar(_context, usuarioId, disponible ? "PlatilloDisponible" : "PlatilloAgotado", "Platillos", id);
            await _context.SaveChangesAsync();

            var dto = await ObtenerPlatilloAsync(id);
            dto.Mensaje = disponible ? "Platillo disponible." : "Platillo marcado como agotado.";
            return dto;
        }

        public async Task<Respuesta<CategoriaMenuDto>> CrearCategoriaAsync(GuardarCategoriaDto request)
        {
            var nombre = request.Nombre.Trim();
            if (await _context.CategoriasPlatillos.AnyAsync(c => c.Nombre == nombre))
                return Respuesta<CategoriaMenuDto>.Conflicto($"Ya existe la categoría '{nombre}'.");

            var categoria = new CategoriasPlatillo { Nombre = nombre, Activo = true };
            _context.CategoriasPlatillos.Add(categoria);
            await _context.SaveChangesAsync();

            return Respuesta<CategoriaMenuDto>.Ok(new CategoriaMenuDto { Id = categoria.Id, Nombre = categoria.Nombre, Activo = true }, "Categoría creada.");
        }

        public async Task<Respuesta<CategoriaMenuDto>> EditarCategoriaAsync(int id, GuardarCategoriaDto request)
        {
            var categoria = await _context.CategoriasPlatillos.FirstOrDefaultAsync(c => c.Id == id);
            if (categoria == null)
                return Respuesta<CategoriaMenuDto>.NoEncontrado("La categoría no existe.");

            var nombre = request.Nombre.Trim();
            if (await _context.CategoriasPlatillos.AnyAsync(c => c.Nombre == nombre && c.Id != id))
                return Respuesta<CategoriaMenuDto>.Conflicto($"Ya existe la categoría '{nombre}'.");

            categoria.Nombre = nombre;
            categoria.Activo = request.Activo;
            await _context.SaveChangesAsync();

            return Respuesta<CategoriaMenuDto>.Ok(new CategoriaMenuDto { Id = id, Nombre = nombre, Activo = categoria.Activo }, "Categoría actualizada.");
        }

        // ==================================================================
        // PEDIDOS
        // ==================================================================

        public async Task<Respuesta<PedidoDto>> CrearPedidoAsync(CrearPedidoDto request, UsuarioActualDto usuario)
        {
            var errores = new List<string>();

            // ---------- 1. Cliente: el huésped siempre pide a su nombre ----------
            int? clienteId = usuario.EsPersonal ? request.ClienteId : await ClienteDelUsuarioAsync(usuario.UsuarioId);
            if (clienteId == null)
                return Respuesta<PedidoDto>.Error(usuario.EsPersonal
                    ? "Indica el ClienteId del pedido."
                    : "Tu usuario no tiene un cliente asociado. Completa tu perfil en /api/Perfil/cliente.");

            if (!await _context.Clientes.AnyAsync(c => c.Id == clienteId && c.Activo))
                return Respuesta<PedidoDto>.NoEncontrado("El cliente no existe o está inactivo.");

            // ---------- 2. Modalidad ----------
            var modalidad = Modalidades.FirstOrDefault(m => m.Equals(request.Modalidad?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (modalidad == null)
                return Respuesta<PedidoDto>.Error("La modalidad debe ser RoomService, Mesa o Piscina.");

            // ---------- 3. Estadía activa (para RoomService o cargo a la habitación) ----------
            int? reservacionId = null;
            int? habitacionId = null;

            if (modalidad == "RoomService" || request.CargoAHabitacion)
            {
                var estadias = await _context.ReservacionHabitaciones.AsNoTracking()
                    .Where(rh => rh.Reservacion.ClienteId == clienteId
                              && rh.Reservacion.Estado.Codigo == "EnCurso"
                              && rh.Reservacion.Estadia != null
                              && rh.Reservacion.Estadia.CheckOutRealUtc == null)
                    .Select(rh => new { rh.ReservacionId, rh.HabitacionId, rh.Habitacion.Numero })
                    .ToListAsync();

                if (estadias.Count == 0)
                    return Respuesta<PedidoDto>.Error(modalidad == "RoomService"
                        ? "El servicio a la habitación solo está disponible con una estadía activa (check-in hecho)."
                        : "Solo se puede cargar a la habitación si el cliente tiene una estadía activa.");

                if (modalidad == "RoomService")
                {
                    if (request.HabitacionId == null)
                        return Respuesta<PedidoDto>.Error("Indica la habitación a la que se lleva el pedido.");

                    var estadia = estadias.FirstOrDefault(e => e.HabitacionId == request.HabitacionId);
                    if (estadia == null)
                        return Respuesta<PedidoDto>.Error("Esa habitación no pertenece a una estadía activa del cliente.");

                    reservacionId = estadia.ReservacionId;
                    habitacionId = estadia.HabitacionId;
                }
                else
                {
                    var estadia = request.HabitacionId != null
                        ? estadias.FirstOrDefault(e => e.HabitacionId == request.HabitacionId)
                        : estadias.FirstOrDefault();
                    if (estadia == null)
                        return Respuesta<PedidoDto>.Error("Esa habitación no pertenece a una estadía activa del cliente.");

                    reservacionId = estadia.ReservacionId;
                    habitacionId = estadia.HabitacionId;
                }
            }

            // ---------- 4. Fecha deseada ----------
            DateTime? fechaDeseadaUtc = null;
            if (request.FechaHoraDeseada.HasValue)
            {
                var f = request.FechaHoraDeseada.Value;
                fechaDeseadaUtc = f.Kind == DateTimeKind.Utc ? f : DateTime.SpecifyKind(f, DateTimeKind.Local).ToUniversalTime();

                if (fechaDeseadaUtc <= DateTime.UtcNow)
                    errores.Add("La fecha y hora deseada debe ser futura.");
                else if (fechaDeseadaUtc > DateTime.UtcNow.AddDays(7))
                    errores.Add("Los pedidos se pueden programar con máximo 7 días de anticipación.");
            }

            // ---------- 5. Platillos (precios desde la BD) ----------
            if (request.Items.Count == 0)
                errores.Add("El pedido debe tener al menos un platillo.");

            var items = request.Items
                .GroupBy(i => i.PlatilloId)
                .Select(g => new { PlatilloId = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
                .ToList();

            var ids = items.Select(i => i.PlatilloId).ToList();
            var platillos = await _context.Platillos.AsNoTracking()
                .Include(p => p.Categoria)
                .Where(p => ids.Contains(p.Id))
                .ToListAsync();

            foreach (var item in items)
            {
                var p = platillos.FirstOrDefault(x => x.Id == item.PlatilloId);
                if (p == null)
                    errores.Add($"El platillo {item.PlatilloId} no existe.");
                else if (!p.Activo || !p.Disponible || !p.Categoria.Activo)
                    errores.Add($"'{p.Nombre}' no está disponible en este momento.");
                if (item.Cantidad < 1 || item.Cantidad > 50)
                    errores.Add($"La cantidad del platillo {item.PlatilloId} debe estar entre 1 y 50.");
            }

            if (errores.Count > 0)
                return Respuesta<PedidoDto>.Error("No se pudo crear el pedido.", errores);

            // ---------- 6. Montos ----------
            var detalle = items.Select(i =>
            {
                var p = platillos.FirstOrDefault(x => x.Id == i.PlatilloId)
                        ?? throw new InvalidOperationException($"El platillo {i.PlatilloId} no existe.");
                return new DetallePedido
                {
                    PlatilloId = p.Id,
                    Cantidad = i.Cantidad,
                    PrecioUnitario = p.Precio,
                    Subtotal = p.Precio * i.Cantidad
                };
            }).ToList();

            var subtotal = detalle.Sum(d => d.Subtotal);
            decimal montoDescuento = 0m;
            int? descuentoId = null;

            if (!string.IsNullOrWhiteSpace(request.CodigoDescuento))
            {
                var codigo = request.CodigoDescuento.Trim().ToUpperInvariant();
                var hoy = DateOnly.FromDateTime(DateTime.Today);
                var d = await _context.Descuentos.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigo);

                if (d == null || !d.Activo || !d.AplicaRestaurante || hoy < d.FechaInicio || hoy > d.FechaFin)
                    return Respuesta<PedidoDto>.Error($"El código '{codigo}' no es válido para el restaurante.");

                montoDescuento = d.TipoValor == "MontoFijo"
                    ? Math.Min(d.Valor, subtotal)
                    : ReglasHotel.Redondear(subtotal * d.Valor / 100m);
                descuentoId = d.Id;
            }

            var recargo = modalidad == "RoomService"
                ? ReglasHotel.Redondear((subtotal - montoDescuento) * _politicas.PorcentajeRecargoRoomService / 100m)
                : 0m;

            var impuesto = await _context.Impuestos.AsNoTracking()
                .FirstOrDefaultAsync(i => i.Codigo == _politicas.CodigoImpuestoRestaurante && i.Activo && i.AplicaRestaurante);
            if (impuesto == null)
                return Respuesta<PedidoDto>.Error($"No se encontró el impuesto '{_politicas.CodigoImpuestoRestaurante}' para restaurante.");

            var montoImpuestos = ReglasHotel.Redondear((subtotal - montoDescuento + recargo) * impuesto.Porcentaje / 100m);
            var estadoPendiente = await _context.Estados.FirstAsync(e => e.Entidad == ReglasHotel.EntidadPedido && e.Codigo == "Pendiente");

            var pedido = new PedidosRestaurante
            {
                ClienteId = clienteId.Value,
                ReservacionId = reservacionId,
                HabitacionId = habitacionId,
                EstadoId = estadoPendiente.Id,
                DescuentoId = descuentoId,
                ImpuestoId = impuesto.Id,
                Modalidad = modalidad,
                CargoAhabitacion = request.CargoAHabitacion && reservacionId != null,
                FechaPedidoUtc = DateTime.UtcNow,
                FechaHoraDeseadaUtc = fechaDeseadaUtc,
                Instrucciones = ReglasHotel.Recortar(request.Instrucciones, 500),
                Subtotal = subtotal,
                MontoDescuento = montoDescuento,
                Recargo = recargo,
                MontoImpuestos = montoImpuestos,
                Total = subtotal - montoDescuento + recargo + montoImpuestos
            };
            foreach (var d in detalle)
                pedido.DetallePedidos.Add(d);

            _context.PedidosRestaurantes.Add(pedido);
            await _context.SaveChangesAsync();

            ReglasHotel.Auditar(_context, usuario.UsuarioId, "CrearPedido", "PedidosRestaurante", pedido.Id,
                $"{modalidad}; Total {pedido.Total:N2}; CargoAHabitacion {pedido.CargoAhabitacion}");
            await _context.SaveChangesAsync();

            var dto = await ProyectarPedidos(_context.PedidosRestaurantes.Where(p => p.Id == pedido.Id)).FirstOrDefaultAsync();
            if (dto == null)
                return Respuesta<PedidoDto>.NoEncontrado("No se pudo recuperar el pedido recién creado.");

            return Respuesta<PedidoDto>.Ok(dto,
                $"Pedido #{pedido.Id} recibido. Tiempo estimado: {dto.TiempoEstimadoMin} min." +
                (pedido.CargoAhabitacion ? " Se cargará a tu cuenta de habitación." : " Se paga al recibirlo."));
        }

        public async Task<Respuesta<PedidoDto>> CambiarEstadoAsync(int pedidoId, CambiarEstadoPedidoDto request, UsuarioActualDto usuario, bool esCocina)
        {
            var pedido = await _context.PedidosRestaurantes
                .Include(p => p.Estado)
                .Include(p => p.Reservacion).ThenInclude(r => r!.Estado)
                .FirstOrDefaultAsync(p => p.Id == pedidoId);

            if (pedido == null)
                return Respuesta<PedidoDto>.NoEncontrado("El pedido no existe.");

            // El huésped solo puede ver/cancelar sus propios pedidos
            var esHuesped = !usuario.EsPersonal && !esCocina;
            if (esHuesped && pedido.ClienteId != await ClienteDelUsuarioAsync(usuario.UsuarioId))
                return Respuesta<PedidoDto>.NoEncontrado("El pedido no existe.");

            var actual = pedido.Estado.Codigo;
            var nuevo = Transiciones.Keys.FirstOrDefault(k => k.Equals(request.CodigoEstado?.Trim(), StringComparison.OrdinalIgnoreCase));
            if (nuevo == null)
                return Respuesta<PedidoDto>.Error("Estado inválido. Usa: Confirmado, EnPreparacion, Listo, EnCamino, Entregado o Cancelado.");

            if (!Transiciones[actual].Contains(nuevo))
                return Respuesta<PedidoDto>.Conflicto($"No se puede pasar de '{pedido.Estado.Nombre}' a '{nuevo}'.",
                    new List<string> { "Siguientes estados válidos: " + (Transiciones[actual].Length == 0 ? "ninguno" : string.Join(", ", Transiciones[actual])) });

            if (nuevo == "EnCamino" && pedido.Modalidad != "RoomService")
                return Respuesta<PedidoDto>.Error("'En camino' solo aplica a pedidos de servicio a la habitación.");

            if (esHuesped && nuevo != "Cancelado")
                return Respuesta<PedidoDto>.Prohibido("Solo puedes cancelar tu pedido (antes de que se empiece a preparar).");

            if (esCocina && !usuario.EsPersonal && !EstadosCocina.Contains(nuevo))
                return Respuesta<PedidoDto>.Prohibido("La cocina solo puede confirmar, preparar y marcar como listo.");

            if (pedido.CargoAhabitacion && pedido.Reservacion?.Estado.Codigo == "Completada")
                return Respuesta<PedidoDto>.Error("La reservación ya hizo check-out; este pedido ya fue facturado.");

            var estadoNuevo = await _context.Estados.FirstAsync(e => e.Entidad == ReglasHotel.EntidadPedido && e.Codigo == nuevo);
            pedido.EstadoId = estadoNuevo.Id;
            if (nuevo == "Listo")
                pedido.FechaListoUtc = DateTime.UtcNow;

            ReglasHotel.Auditar(_context, usuario.UsuarioId, "CambiarEstadoPedido", "PedidosRestaurante", pedido.Id,
                $"{actual} -> {nuevo}" + (string.IsNullOrWhiteSpace(request.Motivo) ? "" : $". {request.Motivo.Trim()}"));

            await _context.SaveChangesAsync(); // RowVersion: si dos personas lo cambian a la vez -> 409 (middleware)

            var dto = await ProyectarPedidos(_context.PedidosRestaurantes.Where(p => p.Id == pedidoId)).FirstOrDefaultAsync();
            if (dto == null)
                return Respuesta<PedidoDto>.NoEncontrado("El pedido no existe.");

            return Respuesta<PedidoDto>.Ok(dto, $"Pedido #{pedidoId}: {estadoNuevo.Nombre}.");
        }

        public async Task<Respuesta<PedidoDto>> ObtenerPedidoAsync(int pedidoId, UsuarioActualDto usuario)
        {
            var dto = await ProyectarPedidos(_context.PedidosRestaurantes.Where(p => p.Id == pedidoId)).FirstOrDefaultAsync();
            if (dto == null)
                return Respuesta<PedidoDto>.NoEncontrado("El pedido no existe.");

            if (!usuario.EsPersonal && dto.ClienteId != await ClienteDelUsuarioAsync(usuario.UsuarioId))
                return Respuesta<PedidoDto>.NoEncontrado("El pedido no existe.");

            return Respuesta<PedidoDto>.Ok(dto);
        }

        public async Task<Respuesta<Paginado<PedidoDto>>> ListarPedidosAsync(FiltroPedidosDto filtro, CancellationToken ct = default)
        {
            var query = _context.PedidosRestaurantes.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filtro.CodigoEstado))
                query = query.Where(p => p.Estado.Codigo == filtro.CodigoEstado);
            if (!string.IsNullOrWhiteSpace(filtro.Modalidad))
                query = query.Where(p => p.Modalidad == filtro.Modalidad);
            if (filtro.ReservacionId.HasValue)
                query = query.Where(p => p.ReservacionId == filtro.ReservacionId.Value);
            if (filtro.Desde.HasValue)
            {
                var desde = filtro.Desde.Value.ToDateTime(TimeOnly.MinValue).ToUniversalTime();
                query = query.Where(p => p.FechaPedidoUtc >= desde);
            }
            if (filtro.Hasta.HasValue)
            {
                var hasta = filtro.Hasta.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).ToUniversalTime();
                query = query.Where(p => p.FechaPedidoUtc < hasta);
            }

            var total = await query.CountAsync(ct);
            var (pagina, tamano) = Paginado<PedidoDto>.Normalizar(filtro.Pagina, filtro.TamanoPagina);

            var items = await ProyectarPedidos(query.OrderByDescending(p => p.FechaPedidoUtc))
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync(ct);

            return Respuesta<Paginado<PedidoDto>>.Ok(Paginado<PedidoDto>.Crear(items, pagina, tamano, total));
        }

        public async Task<Respuesta<List<PedidoDto>>> ListarMisPedidosAsync(UsuarioActualDto usuario)
        {
            var clienteId = await ClienteDelUsuarioAsync(usuario.UsuarioId);
            if (clienteId == null)
                return Respuesta<List<PedidoDto>>.Ok(new List<PedidoDto>(), "Tu usuario aún no tiene un cliente asociado.");

            var lista = await ProyectarPedidos(_context.PedidosRestaurantes
                    .Where(p => p.ClienteId == clienteId.Value)
                    .OrderByDescending(p => p.FechaPedidoUtc))
                .ToListAsync();
            return Respuesta<List<PedidoDto>>.Ok(lista);
        }

        // Pantalla de cocina: pedidos activos, primero los programados más próximos y luego por orden de llegada
        public async Task<Respuesta<List<PedidoDto>>> ColaCocinaAsync()
        {
            var lista = await ProyectarPedidos(_context.PedidosRestaurantes
                    .Where(p => EstadosActivosCocina.Contains(p.Estado.Codigo))
                    .OrderBy(p => p.FechaHoraDeseadaUtc ?? p.FechaPedidoUtc))
                .ToListAsync();
            return Respuesta<List<PedidoDto>>.Ok(lista, $"{lista.Count} pedido(s) activo(s).");
        }

        // ==================================================================
        // AUXILIARES
        // ==================================================================

        private async Task<int?> ClienteDelUsuarioAsync(int? usuarioId)
        {
            if (usuarioId == null) return null;
            return await _context.Usuarios.Where(u => u.Id == usuarioId.Value).Select(u => u.ClienteId).FirstOrDefaultAsync();
        }

        private async Task<Respuesta<PlatilloDto>?> ValidarPlatilloAsync(GuardarPlatilloDto r, int? idActual)
        {
            var nombre = r.Nombre.Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                return Respuesta<PlatilloDto>.Error("El nombre es obligatorio.");
            if (r.Precio <= 0)
                return Respuesta<PlatilloDto>.Error("El precio debe ser mayor a 0.");
            if (r.TiempoPreparacionMin <= 0)
                return Respuesta<PlatilloDto>.Error("El tiempo de preparación debe ser mayor a 0.");
            if (!await _context.CategoriasPlatillos.AnyAsync(c => c.Id == r.CategoriaId))
                return Respuesta<PlatilloDto>.Error("La categoría no existe.");
            if (await _context.Platillos.AnyAsync(p => p.Nombre == nombre && p.Id != idActual))
                return Respuesta<PlatilloDto>.Conflicto($"Ya existe un platillo llamado '{nombre}'.");
            return null;
        }

        private static void CopiarPlatillo(GuardarPlatilloDto r, Platillo p)
        {
            p.CategoriaId = r.CategoriaId;
            p.Nombre = r.Nombre.Trim();
            p.Descripcion = ReglasHotel.Recortar(r.Descripcion, 500);
            p.Precio = ReglasHotel.Redondear(r.Precio);
            p.TiempoPreparacionMin = r.TiempoPreparacionMin;
            p.ImagenUrl = ReglasHotel.Recortar(r.ImagenUrl, 400);
            p.Disponible = r.Disponible;
            p.Activo = r.Activo;
        }

        private static IQueryable<PlatilloDto> ProyectarPlatillos(IQueryable<Platillo> query) =>
            query.AsNoTracking().Select(p => new PlatilloDto
            {
                Id = p.Id,
                CategoriaId = p.CategoriaId,
                Categoria = p.Categoria.Nombre,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                Precio = p.Precio,
                TiempoPreparacionMin = p.TiempoPreparacionMin,
                ImagenUrl = p.ImagenUrl,
                Disponible = p.Disponible,
                Activo = p.Activo
            });

        private static IQueryable<PedidoDto> ProyectarPedidos(IQueryable<PedidosRestaurante> query) =>
            query.AsNoTracking().Select(p => new PedidoDto
            {
                Id = p.Id,
                ClienteId = p.ClienteId,
                Cliente = p.Cliente.Nombres + " " + p.Cliente.Apellidos,
                ReservacionId = p.ReservacionId,
                CodigoReservacion = p.Reservacion != null ? p.Reservacion.Codigo : null,
                Habitacion = p.Habitacion != null ? p.Habitacion.Numero : null,
                Modalidad = p.Modalidad,
                CargoAHabitacion = p.CargoAhabitacion,
                EstadoCodigo = p.Estado.Codigo,
                Estado = p.Estado.Nombre,
                FechaPedidoUtc = p.FechaPedidoUtc,
                FechaHoraDeseadaUtc = p.FechaHoraDeseadaUtc,
                FechaListoUtc = p.FechaListoUtc,
                TiempoEstimadoMin = p.DetallePedidos.Select(d => (int?)d.Platillo.TiempoPreparacionMin).Max() ?? 15,
                Instrucciones = p.Instrucciones,
                Descuento = p.Descuento != null ? p.Descuento.Nombre : null,
                Subtotal = p.Subtotal,
                MontoDescuento = p.MontoDescuento,
                Recargo = p.Recargo,
                MontoImpuestos = p.MontoImpuestos,
                Total = p.Total,
                Detalle = p.DetallePedidos.Select(d => new DetallePedidoDto
                {
                    PlatilloId = d.PlatilloId,
                    Platillo = d.Platillo.Nombre,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Subtotal = d.Subtotal
                }).ToList()
            });
    }
}
