-- ============================================================================
-- DATOS DE PRUEBA: habitaciones y clientes
-- Se puede correr varias veces: solo inserta lo que no exista.
-- Ejecutar en SQL Server Management Studio sobre la base HotelDB.
-- ============================================================================
USE HotelDB;
GO

DECLARE @Disponible INT = (SELECT Id FROM Estados WHERE Entidad = 'Habitacion' AND Codigo = 'Disponible');

-- ---------- Habitaciones ----------
;WITH Datos (Numero, Piso, TipoNombre) AS (
    SELECT * FROM (VALUES
        ('101', 1, 'Simple'),
        ('102', 1, 'Simple'),
        ('103', 1, 'Doble Estándar'),
        ('104', 1, 'Doble Estándar'),
        ('105', 1, 'Familiar'),
        ('201', 2, 'Doble Estándar'),
        ('202', 2, 'Doble Estándar'),
        ('203', 2, 'Suite Ejecutiva'),
        ('204', 2, 'Suite Ejecutiva'),
        ('205', 2, 'Familiar'),
        ('301', 3, 'Suite Ejecutiva'),
        ('302', 3, 'Suite Presidencial')
    ) v (Numero, Piso, TipoNombre)
)
INSERT INTO Habitaciones (Numero, Piso, TipoHabitacionId, EstadoId, PrecioPorNoche, Activo)
SELECT d.Numero, d.Piso, t.Id, @Disponible, t.PrecioBasePorNoche, 1
FROM Datos d
JOIN TiposHabitacion t ON t.Nombre = d.TipoNombre
WHERE NOT EXISTS (SELECT 1 FROM Habitaciones h WHERE h.Numero = d.Numero);

-- ---------- Camas (según el tipo de habitación) ----------
INSERT INTO HabitacionCamas (HabitacionId, TipoCamaId, Cantidad)
SELECT h.Id, c.Id, x.Cantidad
FROM Habitaciones h
JOIN TiposHabitacion t ON t.Id = h.TipoHabitacionId
JOIN (VALUES
        ('Simple',             'Individual', 1),
        ('Doble Estándar',     'Matrimonial', 1),
        ('Suite Ejecutiva',    'Queen', 1),
        ('Suite Ejecutiva',    'Sofá Cama', 1),
        ('Suite Presidencial', 'King', 1),
        ('Suite Presidencial', 'Queen', 1),
        ('Familiar',           'Queen', 1),
        ('Familiar',           'Individual', 2)
     ) x (TipoNombre, CamaNombre, Cantidad) ON x.TipoNombre = t.Nombre
JOIN TiposCama c ON c.Nombre = x.CamaNombre
WHERE NOT EXISTS (SELECT 1 FROM HabitacionCamas hc WHERE hc.HabitacionId = h.Id AND hc.TipoCamaId = c.Id);

-- ---------- Amenidades: Wi-Fi y A/C en todas; extras en suites ----------
INSERT INTO HabitacionAmenidades (HabitacionId, AmenidadId)
SELECT h.Id, a.Id
FROM Habitaciones h
JOIN TiposHabitacion t ON t.Id = h.TipoHabitacionId
JOIN Amenidades a ON a.Nombre IN ('Wi-Fi Alta Velocidad', 'Aire Acondicionado')
    OR (t.Nombre IN ('Suite Ejecutiva', 'Suite Presidencial') AND a.Nombre IN ('Minibar', 'Caja Fuerte', 'Balcón Privado'))
    OR (t.Nombre = 'Suite Presidencial' AND a.Nombre IN ('Jacuzzi', 'Vista al Mar'))
WHERE NOT EXISTS (SELECT 1 FROM HabitacionAmenidades ha WHERE ha.HabitacionId = h.Id AND ha.AmenidadId = a.Id);

-- ---------- Clientes ----------
INSERT INTO Clientes (TipoDocumentoId, NumeroDocumento, TipoClienteId, Nombres, Apellidos, Nacionalidad, FechaNacimiento, Email, Telefono)
SELECT td.Id, x.Numero, tc.Id, x.Nombres, x.Apellidos, x.Nacionalidad, x.Nacimiento, x.Email, x.Telefono
FROM (VALUES
        ('CEDULA',    '112340567', 'Regular',     N'Ana',    N'Mora Solís',     N'Costarricense', CAST('1995-04-12' AS DATE), 'ana.mora@correo.com',     '8888-1111'),
        ('CEDULA',    '205670891', 'Corporativo', N'Luis',   N'Vargas Rojas',   N'Costarricense', CAST('1988-09-30' AS DATE), 'luis.vargas@empresa.com', '8888-2222'),
        ('PASAPORTE', 'X1234567',  'VIP',         N'Carla',  N'Méndez Ruiz',    N'Mexicana',      CAST('1979-01-05' AS DATE), 'carla.mendez@correo.com', NULL)
     ) x (TipoDoc, Numero, TipoCliente, Nombres, Apellidos, Nacionalidad, Nacimiento, Email, Telefono)
JOIN TiposDocumento td ON td.Codigo = x.TipoDoc
JOIN TiposCliente tc ON tc.Nombre = x.TipoCliente
WHERE NOT EXISTS (SELECT 1 FROM Clientes c WHERE c.TipoDocumentoId = td.Id AND c.NumeroDocumento = x.Numero)
  AND NOT EXISTS (SELECT 1 FROM Clientes c WHERE c.Email = x.Email);

SELECT Id, Numero, Piso FROM Habitaciones ORDER BY Numero;
SELECT Id, Nombres, Apellidos, NumeroDocumento FROM Clientes ORDER BY Id;
