-- ============================================================================
-- OBJETOS DE BASE DE DATOS: índices, funciones, vistas, procedimientos y platillos
-- Ejecutar DESPUÉS de HotelBD.sql. Se puede ejecutar varias veces (CREATE OR ALTER / IF NOT EXISTS).
-- Los reportes de la API (/api/Reportes) usan estas vistas y procedimientos.
-- ============================================================================
USE HotelDB;
GO

-- ============================================================================
-- 1. ÍNDICES (búsquedas de disponibilidad, estados de cuenta, cocina y auditoría)
-- ============================================================================
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Reservaciones_Fechas')
    CREATE INDEX IX_Reservaciones_Fechas ON Reservaciones (FechaInicio, FechaFin) INCLUDE (EstadoId, ClienteId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Reservaciones_Cliente')
    CREATE INDEX IX_Reservaciones_Cliente ON Reservaciones (ClienteId) INCLUDE (EstadoId, FechaInicio, FechaFin, Total);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ReservacionHabitaciones_Habitacion')
    CREATE INDEX IX_ReservacionHabitaciones_Habitacion ON ReservacionHabitaciones (HabitacionId) INCLUDE (ReservacionId, TarifaFinalNoche);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HuespedesReservacion_Reservacion')
    CREATE INDEX IX_HuespedesReservacion_Reservacion ON HuespedesReservacion (ReservacionId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HistorialReservacion_Reservacion')
    CREATE INDEX IX_HistorialReservacion_Reservacion ON HistorialReservacion (ReservacionId, FechaUtc);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_HistorialEstadoHabitacion_Habitacion')
    CREATE INDEX IX_HistorialEstadoHabitacion_Habitacion ON HistorialEstadoHabitacion (HabitacionId, FechaUtc);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Pagos_Reservacion')
    CREATE INDEX IX_Pagos_Reservacion ON Pagos (ReservacionId) INCLUDE (Tipo, Monto, EstadoId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Pagos_Fecha')
    CREATE INDEX IX_Pagos_Fecha ON Pagos (FechaPagoUtc) INCLUDE (Tipo, Monto, MetodoPago, EstadoId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_CargosAdicionales_Reservacion')
    CREATE INDEX IX_CargosAdicionales_Reservacion ON CargosAdicionales (ReservacionId) INCLUDE (Total);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Pedidos_Estado')
    CREATE INDEX IX_Pedidos_Estado ON PedidosRestaurante (EstadoId, FechaPedidoUtc);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Pedidos_Reservacion')
    CREATE INDEX IX_Pedidos_Reservacion ON PedidosRestaurante (ReservacionId) INCLUDE (CargoAHabitacion, Total, EstadoId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_DetallePedidos_Platillo')
    CREATE INDEX IX_DetallePedidos_Platillo ON DetallePedidos (PlatilloId) INCLUDE (Cantidad, Subtotal);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Clientes_Nombre')
    CREATE INDEX IX_Clientes_Nombre ON Clientes (Apellidos, Nombres);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RefreshTokens_Usuario')
    CREATE INDEX IX_RefreshTokens_Usuario ON RefreshTokens (UsuarioId) WHERE FechaRevocacionUtc IS NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Auditoria_Fecha')
    CREATE INDEX IX_Auditoria_Fecha ON Auditoria (FechaUtc) INCLUDE (UsuarioId, Accion, Entidad, EntidadId);
GO

-- ============================================================================
-- 2. FUNCIONES
-- ============================================================================

-- Noches entre dos fechas (regla [entrada, salida))
CREATE OR ALTER FUNCTION dbo.fn_NochesEntre (@Inicio DATE, @Fin DATE)
RETURNS INT
AS
BEGIN
    RETURN CASE WHEN @Fin > @Inicio THEN DATEDIFF(DAY, @Inicio, @Fin) ELSE 0 END;
END;
GO

-- 1 si la habitación está libre entre esas fechas (no cuenta reservas Canceladas ni Completadas)
CREATE OR ALTER FUNCTION dbo.fn_HabitacionDisponible (@HabitacionId INT, @Inicio DATE, @Fin DATE)
RETURNS BIT
AS
BEGIN
    IF EXISTS (
        SELECT 1
        FROM ReservacionHabitaciones rh
        JOIN Reservaciones r ON r.Id = rh.ReservacionId
        JOIN Estados e ON e.Id = r.EstadoId
        WHERE rh.HabitacionId = @HabitacionId
          AND e.Codigo NOT IN ('Cancelada', 'Completada')
          AND @Inicio < r.FechaFin
          AND @Fin > r.FechaInicio
    )
        RETURN 0;

    IF EXISTS (
        SELECT 1 FROM Habitaciones h JOIN Estados e ON e.Id = h.EstadoId
        WHERE h.Id = @HabitacionId AND (h.Activo = 0 OR e.Codigo IN ('EnMantenimiento', 'Bloqueada'))
    )
        RETURN 0;

    RETURN 1;
END;
GO

-- Saldo de una reservación: hospedaje + cargos + restaurante cargado a la habitación - pagos netos
CREATE OR ALTER FUNCTION dbo.fn_SaldoReservacion (@ReservacionId INT)
RETURNS DECIMAL(18,2)
AS
BEGIN
    DECLARE @Hospedaje DECIMAL(18,2) = (SELECT Total FROM Reservaciones WHERE Id = @ReservacionId);
    DECLARE @Cargos DECIMAL(18,2) = (SELECT ISNULL(SUM(Total), 0) FROM CargosAdicionales WHERE ReservacionId = @ReservacionId);
    DECLARE @Restaurante DECIMAL(18,2) = (
        SELECT ISNULL(SUM(p.Total), 0)
        FROM PedidosRestaurante p JOIN Estados e ON e.Id = p.EstadoId
        WHERE p.ReservacionId = @ReservacionId AND p.CargoAHabitacion = 1 AND e.Codigo <> 'Cancelado');
    DECLARE @Pagado DECIMAL(18,2) = (
        SELECT ISNULL(SUM(CASE WHEN p.Tipo = 'Reverso' THEN -p.Monto ELSE p.Monto END), 0)
        FROM Pagos p JOIN Estados e ON e.Id = p.EstadoId
        WHERE p.ReservacionId = @ReservacionId AND e.Codigo = 'Confirmado');

    RETURN ISNULL(@Hospedaje, 0) + @Cargos + @Restaurante - @Pagado;
END;
GO

-- Ocupación día por día en un rango (función con valores de tabla)
CREATE OR ALTER FUNCTION dbo.fn_OcupacionPorRango (@Desde DATE, @Hasta DATE)
RETURNS TABLE
AS
RETURN
(
    WITH Dias AS (
        SELECT TOP (CASE WHEN @Hasta >= @Desde THEN DATEDIFF(DAY, @Desde, @Hasta) + 1 ELSE 0 END)
               DATEADD(DAY, CAST(ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS INT) - 1, @Desde) AS Fecha
        FROM sys.all_objects a CROSS JOIN sys.all_objects b
    )
    SELECT
        d.Fecha,
        (SELECT COUNT(*) FROM Habitaciones h WHERE h.Activo = 1) AS HabitacionesActivas,
        (SELECT COUNT(DISTINCT rh.HabitacionId)
           FROM ReservacionHabitaciones rh
           JOIN Reservaciones r ON r.Id = rh.ReservacionId
           JOIN Estados e ON e.Id = r.EstadoId
          WHERE e.Codigo IN ('Confirmada', 'EnCurso', 'Completada')
            AND d.Fecha >= r.FechaInicio AND d.Fecha < r.FechaFin) AS HabitacionesOcupadas
    FROM Dias d
);
GO

-- ============================================================================
-- 3. VISTAS
-- ============================================================================

-- Estado actual de cada habitación con el huésped que la ocupa (si hay check-in)
CREATE OR ALTER VIEW dbo.vw_EstadoHabitaciones
AS
SELECT
    h.Id AS HabitacionId,
    h.Numero,
    h.Piso,
    t.Nombre AS TipoHabitacion,
    e.Nombre AS Estado,
    h.PrecioPorNoche,
    h.Activo,
    huesped.Cliente AS HuespedActual,
    huesped.FechaFin AS FechaSalida
FROM Habitaciones h
JOIN TiposHabitacion t ON t.Id = h.TipoHabitacionId
JOIN Estados e ON e.Id = h.EstadoId
OUTER APPLY (
    SELECT TOP 1 c.Nombres + N' ' + c.Apellidos AS Cliente, r.FechaFin
    FROM ReservacionHabitaciones rh
    JOIN Reservaciones r ON r.Id = rh.ReservacionId
    JOIN Estados er ON er.Id = r.EstadoId
    JOIN Clientes c ON c.Id = r.ClienteId
    WHERE rh.HabitacionId = h.Id AND er.Codigo = 'EnCurso'
) huesped;
GO

-- Ingresos por día y método de pago (abonos menos reversos)
CREATE OR ALTER VIEW dbo.vw_IngresosPorDia
AS
SELECT
    CAST(p.FechaPagoUtc AS DATE) AS Fecha,
    p.MetodoPago,
    CAST(SUM(CASE WHEN p.Tipo = 'Abono' THEN p.Monto ELSE 0 END) AS DECIMAL(18,2)) AS Abonos,
    CAST(SUM(CASE WHEN p.Tipo = 'Reverso' THEN p.Monto ELSE 0 END) AS DECIMAL(18,2)) AS Reversos,
    CAST(SUM(CASE WHEN p.Tipo = 'Reverso' THEN -p.Monto ELSE p.Monto END) AS DECIMAL(18,2)) AS Neto,
    COUNT(*) AS CantidadPagos
FROM Pagos p
JOIN Estados e ON e.Id = p.EstadoId
WHERE e.Codigo = 'Confirmado'
GROUP BY CAST(p.FechaPagoUtc AS DATE), p.MetodoPago;
GO

-- Clientes frecuentes: reservaciones no canceladas, noches y monto
CREATE OR ALTER VIEW dbo.vw_ClientesFrecuentes
AS
SELECT
    c.Id AS ClienteId,
    c.Nombres + N' ' + c.Apellidos AS Cliente,
    c.Email,
    tc.Nombre AS TipoCliente,
    COUNT(r.Id) AS Reservaciones,
    ISNULL(SUM(DATEDIFF(DAY, r.FechaInicio, r.FechaFin)), 0) AS Noches,
    CAST(ISNULL(SUM(r.Total), 0) AS DECIMAL(18,2)) AS MontoTotal,
    MAX(r.FechaFin) AS UltimaVisita
FROM Clientes c
JOIN TiposCliente tc ON tc.Id = c.TipoClienteId
JOIN Reservaciones r ON r.ClienteId = c.Id
JOIN Estados e ON e.Id = r.EstadoId
WHERE e.Codigo <> 'Cancelada'
GROUP BY c.Id, c.Nombres, c.Apellidos, c.Email, tc.Nombre;
GO

-- Detalle de reservaciones para reportes y exportación
CREATE OR ALTER VIEW dbo.vw_ReservacionesDetalle
AS
SELECT
    r.Id AS ReservacionId,
    r.Codigo,
    c.Nombres + N' ' + c.Apellidos AS Cliente,
    r.FechaInicio,
    r.FechaFin,
    DATEDIFF(DAY, r.FechaInicio, r.FechaFin) AS Noches,
    r.CantidadAdultos,
    r.CantidadNinos,
    e.Nombre AS Estado,
    r.Total,
    dbo.fn_SaldoReservacion(r.Id) AS Saldo,
    r.FechaCreacionUtc
FROM Reservaciones r
JOIN Clientes c ON c.Id = r.ClienteId
JOIN Estados e ON e.Id = r.EstadoId;
GO

-- ============================================================================
-- 4. PROCEDIMIENTOS ALMACENADOS
-- ============================================================================

-- Indicadores del dashboard (una sola fila)
CREATE OR ALTER PROCEDURE dbo.sp_DashboardResumen
    @Hoy DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    IF @Hoy IS NULL SET @Hoy = CAST(GETDATE() AS DATE);
    DECLARE @InicioMes DATE = DATEFROMPARTS(YEAR(@Hoy), MONTH(@Hoy), 1);

    SELECT
        (SELECT COUNT(*) FROM Habitaciones WHERE Activo = 1) AS TotalHabitaciones,
        (SELECT COUNT(*) FROM Habitaciones h JOIN Estados e ON e.Id = h.EstadoId WHERE h.Activo = 1 AND e.Codigo = 'Ocupada') AS HabitacionesOcupadas,
        (SELECT COUNT(*) FROM Habitaciones h JOIN Estados e ON e.Id = h.EstadoId WHERE h.Activo = 1 AND e.Codigo IN ('Disponible', 'Reservada')) AS HabitacionesDisponibles,
        (SELECT COUNT(*) FROM Habitaciones h JOIN Estados e ON e.Id = h.EstadoId WHERE h.Activo = 1 AND e.Codigo = 'EnLimpieza') AS HabitacionesEnLimpieza,
        (SELECT COUNT(*) FROM Habitaciones h JOIN Estados e ON e.Id = h.EstadoId WHERE h.Activo = 1 AND e.Codigo IN ('EnMantenimiento', 'Bloqueada')) AS HabitacionesFueraServicio,
        CAST(ISNULL((SELECT TOP 1 CAST(HabitacionesOcupadas AS DECIMAL(9,2)) * 100 / NULLIF(HabitacionesActivas, 0)
                       FROM dbo.fn_OcupacionPorRango(@Hoy, @Hoy)), 0) AS DECIMAL(5,2)) AS PorcentajeOcupacion,
        (SELECT COUNT(*) FROM Reservaciones r JOIN Estados e ON e.Id = r.EstadoId WHERE r.FechaInicio = @Hoy AND e.Codigo = 'Confirmada') AS LlegadasHoy,
        (SELECT COUNT(*) FROM Reservaciones r JOIN Estados e ON e.Id = r.EstadoId WHERE r.FechaFin = @Hoy AND e.Codigo = 'EnCurso') AS SalidasHoy,
        (SELECT COUNT(*) FROM Reservaciones r JOIN Estados e ON e.Id = r.EstadoId WHERE e.Codigo = 'PendientePago') AS ReservacionesPendientesPago,
        CAST(ISNULL((SELECT SUM(Neto) FROM dbo.vw_IngresosPorDia WHERE Fecha = @Hoy), 0) AS DECIMAL(18,2)) AS IngresosHoy,
        CAST(ISNULL((SELECT SUM(Neto) FROM dbo.vw_IngresosPorDia WHERE Fecha BETWEEN @InicioMes AND @Hoy), 0) AS DECIMAL(18,2)) AS IngresosMes,
        (SELECT COUNT(*) FROM PedidosRestaurante p JOIN Estados e ON e.Id = p.EstadoId
          WHERE e.Codigo IN ('Pendiente', 'Confirmado', 'EnPreparacion', 'Listo', 'EnCamino')) AS PedidosActivos;
END;
GO

-- Ocupación por rango con porcentaje
CREATE OR ALTER PROCEDURE dbo.sp_ReporteOcupacion
    @Desde DATE,
    @Hasta DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        Fecha,
        HabitacionesActivas,
        HabitacionesOcupadas,
        CAST(ISNULL(CAST(HabitacionesOcupadas AS DECIMAL(9,2)) * 100 / NULLIF(HabitacionesActivas, 0), 0) AS DECIMAL(5,2)) AS PorcentajeOcupacion
    FROM dbo.fn_OcupacionPorRango(@Desde, @Hasta)
    ORDER BY Fecha;
END;
GO

-- Ingresos por día y método en un rango
CREATE OR ALTER PROCEDURE dbo.sp_ReporteIngresos
    @Desde DATE,
    @Hasta DATE
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Fecha, MetodoPago, Abonos, Reversos, Neto, CantidadPagos
    FROM dbo.vw_IngresosPorDia
    WHERE Fecha BETWEEN @Desde AND @Hasta
    ORDER BY Fecha, MetodoPago;
END;
GO

-- Platillos más vendidos en un rango (sin pedidos cancelados)
CREATE OR ALTER PROCEDURE dbo.sp_PlatillosMasVendidos
    @Desde DATE,
    @Hasta DATE,
    @Top INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top)
        pl.Id AS PlatilloId,
        pl.Nombre AS Platillo,
        cp.Nombre AS Categoria,
        SUM(d.Cantidad) AS CantidadVendida,
        CAST(SUM(d.Subtotal) AS DECIMAL(18,2)) AS Ingresos
    FROM DetallePedidos d
    JOIN PedidosRestaurante p ON p.Id = d.PedidoId
    JOIN Estados e ON e.Id = p.EstadoId
    JOIN Platillos pl ON pl.Id = d.PlatilloId
    JOIN CategoriasPlatillo cp ON cp.Id = pl.CategoriaId
    WHERE e.Codigo <> 'Cancelado'
      AND CAST(p.FechaPedidoUtc AS DATE) BETWEEN @Desde AND @Hasta
    GROUP BY pl.Id, pl.Nombre, cp.Nombre
    ORDER BY SUM(d.Cantidad) DESC, SUM(d.Subtotal) DESC;
END;
GO

-- Mantenimiento: cancela las reservaciones que nunca pagaron el anticipo y cuya fecha de entrada ya pasó
CREATE OR ALTER PROCEDURE dbo.sp_CancelarReservacionesVencidas
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pendiente INT = (SELECT Id FROM Estados WHERE Entidad = 'Reservacion' AND Codigo = 'PendientePago');
    DECLARE @Cancelada INT = (SELECT Id FROM Estados WHERE Entidad = 'Reservacion' AND Codigo = 'Cancelada');
    DECLARE @Hoy DATE = CAST(GETDATE() AS DATE);

    BEGIN TRANSACTION;

    INSERT INTO HistorialReservacion (ReservacionId, EstadoAnteriorId, EstadoNuevoId, UsuarioId, Motivo)
    SELECT Id, @Pendiente, @Cancelada, NULL, N'Cancelada automáticamente: no se pagó el anticipo antes de la fecha de entrada'
    FROM Reservaciones
    WHERE EstadoId = @Pendiente AND FechaInicio < @Hoy;

    UPDATE Reservaciones
    SET EstadoId = @Cancelada,
        MotivoCancelacion = N'No se pagó el anticipo antes de la fecha de entrada'
    WHERE EstadoId = @Pendiente AND FechaInicio < @Hoy;

    SELECT @@ROWCOUNT AS ReservacionesCanceladas;

    COMMIT TRANSACTION;
END;
GO

-- ============================================================================
-- 5. DATOS: platillos de ejemplo (para el room service del video)
-- ============================================================================
INSERT INTO Platillos (CategoriaId, Nombre, Descripcion, Precio, TiempoPreparacionMin)
SELECT c.Id, x.Nombre, x.Descripcion, x.Precio, x.Tiempo
FROM (VALUES
    ('Entradas',       N'Ceviche de Pescado',     N'Pescado fresco marinado en limón con cebolla y culantro', 9.50, 10),
    ('Entradas',       N'Patacones con Frijoles', N'Plátano verde frito con frijoles molidos y pico de gallo', 6.00, 12),
    ('Entradas',       N'Sopa del Día',           N'Pregunta por la sopa de la casa', 5.50, 8),
    ('Platos Fuertes', N'Casado Típico',          N'Arroz, frijoles, ensalada, plátano maduro y pollo o res', 12.00, 20),
    ('Platos Fuertes', N'Filete de Res',          N'Filete a la parrilla con papas y vegetales', 22.00, 25),
    ('Platos Fuertes', N'Pasta Alfredo',          N'Fettuccine en salsa blanca con pollo', 14.00, 18),
    ('Platos Fuertes', N'Hamburguesa de la Casa', N'Carne angus, queso, tocineta y papas fritas', 13.50, 15),
    ('Bebidas',        N'Café Chorreado',         N'Café costarricense preparado al momento', 2.50, 5),
    ('Bebidas',        N'Batido de Fruta',        N'En agua o en leche: fresa, mango o piña', 4.00, 5),
    ('Bebidas',        N'Limonada con Hierbabuena', N'Limonada natural frappé', 3.50, 5),
    ('Postres',        N'Tres Leches',            N'Queque bañado en tres leches con canela', 5.00, 5),
    ('Postres',        N'Flan de Coco',           N'Flan casero con caramelo', 4.50, 5)
) x (Categoria, Nombre, Descripcion, Precio, Tiempo)
JOIN CategoriasPlatillo c ON c.Nombre = x.Categoria
WHERE NOT EXISTS (SELECT 1 FROM Platillos p WHERE p.Nombre = x.Nombre);
GO

-- Pruebas rápidas
EXEC dbo.sp_DashboardResumen;
SELECT * FROM dbo.vw_EstadoHabitaciones ORDER BY Numero;
SELECT Nombre, Precio FROM Platillos ORDER BY CategoriaId, Nombre;
