# Arquitectura y Diagrama Entidad-Relación

## Arquitectura en Capas

El proyecto sigue una arquitectura en capas bien definida para separar responsabilidades y facilitar el mantenimiento:

1. **Controllers** - Capa de presentación que recibe solicitudes HTTP, valida autorización y retorna respuestas JSON con códigos de estado apropiados (200, 201, 400, 401, 403, 500).

2. **Services** - Capa de aplicación que contiene la lógica de negocio principal, coordina entre repositorios y DTOs, e implementa reglas de validación complejas.

3. **DTOs** - Objetos de transferencia de datos que fluen entre capas para evitar exponer entidades directamente a clientes y definir contratos específicos por operación.

4. **Entities** - Mapeo directo a tablas de SQL Server con definición de llaves primarias, foráneas, relaciones y cardinalidades. Utiliza datos annotations y configuración Fluent API.

5. **Seguridad (JWT + Refresh Token + Roles/Permisos)**:
   - **Login**: Devuelve `accessToken` (valididad corta, ~15 min) y `refreshToken` (valididad larga, ~30 días)
   - **Access Token**: Se envía en el header `Authorization: Bearer {token}` en cada petición segura
   - **Refresh Token**: Se usa para obtener un nuevo access token cuando expira, sin necesidad de volver a iniciar sesión
   - **Roles/Permisos**: Cada endpoint puede requerir roles específicos. Se deniega con 403 si el token no tiene el rol necesario.

6. **Auditoría**: Cada operación crítica se registra en la tabla `AuditorEventos` con: usuario, acción, tabla afectada, ID del registro, cambios JSON, y fecha/hora.

---

### Diagrama Entidad-Relación (Mermaid)

```mermaid
erDiagram
    Usuarios {
        int ID_Usuario "PK"
        string Nombre
        string Email "Único"
        string PasswordHash
        string Rol
        datetime Fecha_Creación
    }

    Habitaciones {
        int ID_Habitacion "PK"
        int Numero
        string Tipo "Simple, Doble, Suite"
        decimal Precio_Noche
        int Capacidad
        string Estado "Disponible, Ocupada, Mantenimiento"
        int Piso
    }

    Clientes {
        int ID_Cliente "PK"
        string Nombre
        string Tipo_Documento
        string Numero_Documento
        string Telefono
        string Email
        string Direccion
    }

    Reservaciones {
        int ID_Reservacion "PK"
        int ID_Cliente "FK → Clientes"
        int ID_Habitacion "FK → Habitaciones"
        DateOnly Fecha_Entrada
        DateOnly Fecha_Salida
        decimal Monto_Anticipo
        string Forma_Pago "Tarjeta, Efectivo, Transferencia"
        string Estado "Pendiente, Confirmada, Cancelada"
        datetime Fecha_Creación
    }

    Estadias {
        int ID_Estadia "PK"
        int ID_Reservacion "FK → Reservaciones"
        int ID_Habitacion "FK → Habitaciones"
        DateOnly Fecha_Check_In
        DateOnly Fecha_Check_Out
        decimal Monto_Total
        string Metodo_Pago
        string Forma_Settlement "Hotel, Cliente"
        string Estado "Check-in, Check-out, Facturado"
    }

    Pedidos_RoomService {
        int ID_Pedido "PK"
        int ID_Estadia "FK → Estadias (opcional)"
        string Articulo
        int Cantidad
        decimal Precio_Unitario
        decimal Monto_Total
        string Metodo_Pago
        string Estado "Pendiente, Preparando, Entregado, Cancelado"
        datetime Fecha_Pedido
    }

    Servicios {
        int ID_Servicio "PK"
        string Nombre
        string Descripción
        decimal Precio
        string Categoria "Desayuno, Almuerzo, Cenas"
    }

    Tipos_Habitacion {
        int ID_Tipo "PK"
        string Nombre
        string Descripción
        decimal Factor_Tarifa
    }

    Facturas {
        int ID_Factura "PK"
        int ID_Estadia "FK → Estadias"
        decimal Subtotal
        decimal Impuesto
        decimal Total
        string Metodo_Pago
        datetime Fecha_Emisión
        string Estado "Pendiente, Paga, Cancelada"
    }

    Auditor_Eventos {
        int ID_Evento "PK"
        int ID_Usuario "FK → Usuarios"
        string Tabla_Afectada
        int Registro_ID
        string Accion "INSERT, UPDATE, DELETE"
        string Cambios "JSON"
        datetime Fecha_Evento
    }

    Usuarios ||--o{ Reservaciones : "realiza"
    Clientes ||--o{ Reservaciones : "es"
    Habitaciones ||--o{ Reservaciones : "reservada"
    Reservaciones ||--o{ Estadias : "da lugar"
    Estadias ||--o{ Pedidos_RoomService : "incluye"
    Estadias ||--o{ Facturas : "genera"
    Servicios ||--o{ Pedidos_RoomService : "es el servicio pedido"
    Tipos_Habitacion ||--|{ Habitaciones : "tiene"
```

### Explicación de Cardinalidades

- **Usuarios → Reservaciones**: (1:N) Un usuario puede tener múltiples reservaciones
- **Clientes → Reservaciones**: (1:N) Un cliente puede tener múltiples reservaciones
- **Habitaciones → Reservaciones**: (1:N) Una habitación tiene muchas reservaciones históricamente, pero una activa a la vez
- **Reservaciones → Estadias**: (1:1) Cada reservación origina exactamente una estancia
- **Estadias → Pedidos_RoomService**: (1:N) Una estancia puede tener múltiples pedidos de room service
- **Estadias → Facturas**: (1:1) Cada estancia genera una factura final
- **Servicios → Pedidos_RoomService**: (1:N) Un servicio puede aparecer en muchos pedidos
- **Tipos_Habitacion → Habitaciones**: (1:N) Un tipo de habitación tiene muchas habitaciones