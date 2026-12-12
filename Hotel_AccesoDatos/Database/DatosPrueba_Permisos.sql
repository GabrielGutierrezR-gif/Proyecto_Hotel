USE HotelDB;
GO

-- 1. Insertar permisos granulares si no existen
INSERT INTO Permisos (Codigo)
SELECT v.Codigo
FROM (VALUES
    ('Usuarios.Administrar'),
    ('Habitaciones.Gestionar'),
    ('Habitaciones.Estado'),
    ('Clientes.Gestionar'),
    ('Reservaciones.Confirmar'),
    ('Pagos.Registrar'),
    ('Pagos.Reversar'),
    ('Estadias.CheckIn'),
    ('Estadias.CheckOut'),
    ('Estadias.Ajustes'),
    ('Restaurante.Menu'),
    ('Restaurante.Cocina'),
    ('Reportes.Ver')
) AS v(Codigo)
WHERE NOT EXISTS (SELECT 1 FROM Permisos p WHERE p.Codigo = v.Codigo);

-- 2. Asignar todos los permisos al rol Admin
INSERT INTO RolPermisos (RolId, PermisoId)
SELECT r.Id, p.Id
FROM Roles r
CROSS JOIN Permisos p
WHERE r.Nombre = 'Admin'
  AND NOT EXISTS (SELECT 1 FROM RolPermisos rp WHERE rp.RolId = r.Id AND rp.PermisoId = p.Id);

-- 3. Asignar permisos específicos al resto de roles operativos
INSERT INTO RolPermisos (RolId, PermisoId)
SELECT r.Id, p.Id
FROM Roles r
JOIN Permisos p ON (
    (r.Nombre = 'Supervisor' AND p.Codigo IN ('Habitaciones.Gestionar', 'Habitaciones.Estado', 'Clientes.Gestionar', 'Reservaciones.Confirmar', 'Pagos.Reversar', 'Estadias.CheckIn', 'Estadias.CheckOut', 'Estadias.Ajustes', 'Restaurante.Menu', 'Reportes.Ver'))
 OR (r.Nombre = 'Recepcionista' AND p.Codigo IN ('Habitaciones.Estado', 'Clientes.Gestionar', 'Reservaciones.Confirmar', 'Pagos.Registrar', 'Estadias.CheckIn', 'Estadias.CheckOut', 'Restaurante.Cocina'))
 OR (r.Nombre = 'Cajero' AND p.Codigo IN ('Pagos.Registrar'))
 OR (r.Nombre = 'PersonalCocina' AND p.Codigo IN ('Restaurante.Menu', 'Restaurante.Cocina'))
 OR (r.Nombre = 'Auditor' AND p.Codigo IN ('Reportes.Ver'))
)
WHERE NOT EXISTS (SELECT 1 FROM RolPermisos rp WHERE rp.RolId = r.Id AND rp.PermisoId = p.Id);
GO

-- Verificar la asignación resultante
SELECT r.Nombre AS Rol, p.Codigo AS Permiso
FROM RolPermisos rp
JOIN Roles r ON r.Id = rp.RolId
JOIN Permisos p ON p.Id = rp.PermisoId
ORDER BY r.Nombre, p.Codigo;