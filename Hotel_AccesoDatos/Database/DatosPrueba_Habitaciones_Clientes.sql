-- ============================================================================
-- DATOS DE PRUEBA: habitaciones, clientes y usuarios por rol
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

-- ---------- Usuarios de prueba (uno por rol). Contraseña de TODOS: Hotel123* ----------
-- El hash es BCrypt (el mismo algoritmo que usa la API). Nunca se guarda la contraseña en texto plano.
DECLARE @Hash VARCHAR(255) = '$2a$11$GQYX82MG53TdD9/k7oBNvOqTkxCJ9RTz3MpDLPFl2vnD5jilxQeyi';

INSERT INTO Usuarios (NombreUsuario, Email, PasswordHash, NombreCompleto, Activo)
SELECT x.Usuario, x.Email, @Hash, x.Nombre, 1
FROM (VALUES
        ('admin',      'admin@hotel.com',      N'Administrador General'),
        ('recepcion',  'recepcion@hotel.com',  N'Rosa Recepción'),
        ('cajero',     'cajero@hotel.com',     N'Carlos Caja'),
        ('cocina',     'cocina@hotel.com',     N'Pedro Cocina'),
        ('auditor',    'auditor@hotel.com',    N'Andrea Auditoría'),
        ('supervisor', 'supervisor@hotel.com', N'Sergio Supervisor'),
        ('huesped',    'ana.mora@correo.com',  N'Ana Mora Solís')
     ) x (Usuario, Email, Nombre)
WHERE NOT EXISTS (SELECT 1 FROM Usuarios u WHERE u.NombreUsuario = x.Usuario OR u.Email = x.Email);

INSERT INTO UsuarioRoles (UsuarioId, RolId)
SELECT u.Id, r.Id
FROM (VALUES
        ('admin', 'Admin'), ('recepcion', 'Recepcionista'), ('cajero', 'Cajero'), ('cocina', 'PersonalCocina'),
        ('auditor', 'Auditor'), ('supervisor', 'Supervisor'), ('huesped', 'Huesped')
     ) x (Usuario, Rol)
JOIN Usuarios u ON u.NombreUsuario = x.Usuario
JOIN Roles r ON r.Nombre = x.Rol
WHERE NOT EXISTS (SELECT 1 FROM UsuarioRoles ur WHERE ur.UsuarioId = u.Id AND ur.RolId = r.Id);

-- El usuario "huesped" queda vinculado con la clienta Ana Mora (para probar la app móvil)
UPDATE u SET ClienteId = c.Id
FROM Usuarios u
JOIN Clientes c ON c.Email = 'ana.mora@correo.com'
WHERE u.NombreUsuario = 'huesped' AND u.ClienteId IS NULL;

SELECT Id, Numero, Piso FROM Habitaciones ORDER BY Numero;
SELECT Id, Nombres, Apellidos, NumeroDocumento FROM Clientes ORDER BY Id;
SELECT u.NombreUsuario, r.Nombre AS Rol, u.ClienteId FROM Usuarios u JOIN UsuarioRoles ur ON ur.UsuarioId = u.Id JOIN Roles r ON r.Id = ur.RolId ORDER BY u.Id;
