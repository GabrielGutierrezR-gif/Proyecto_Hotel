# Manual Técnico y API

## Diccionario de Datos - Tablas Principales

| Tabla | Campo | Tipo | Descripción |
|-------|-------|------|-------------|
| Usuarios | ID_Usuario | int | Llave primaria, identidad autoincremental |
| Usuarios | Nombre | nvarchar(100) | Nombre completo del usuario |
| Usuarios | Email | nvarchar(150) | Correo electrónico (único) |
| Usuarios | PasswordHash | nvarchar(256) | Hash de contraseña por seguridad |
| Usuarios | Rol | nvarchar(50) | Rol del sistema (Administrador, Recepcionista, Restaurante, Huésped) |
| Usuarios | Fecha_Creación | datetime | Fecha y hora de creación del registro |
| Habitaciones | ID_Habitacion | int | Llave primaria |
| Habitaciones | Numero | int | Número físico de la habitación |
| Habitaciones | Tipo | nvarchar(20) | Tipo (Simple, Doble, Suite) |
| Habitaciones | Precio_Noche | decimal(10,2) | Costo por noche |
| Habitaciones | Capacidad | int | Capacidad máxima de huéspedes |
| Habitaciones | Estado | nvarchar(30) | Disponible, Ocupada, Mantenimiento |
| Habitaciones | Piso | int | Número de piso |
| Clientes | ID_Cliente | int | Llave primaria |
| Clientes | Nombre | nvarchar(100) | Nombre completo |
| Clientes | Tipo_Documento | nvarchar(10) | RFC, Pasaporte, Identidad |
| Clientes | Numero_Documento | nvarchar(20) | Número de identificación |
| Clientes | Telefono | nvarchar(20) | Teléfono de contacto |
| Clientes | Email | nvarchar(150) | Correo electrónico |
| Clientes | Direccion | nvarchar(200) | Dirección residencial |
| Reservaciones | ID_Reservacion | int | Llave primaria |
| Reservaciones | ID_Cliente | int | Llave extranjera a Clientes |
| Reservaciones | ID_Habitacion | int | Llave extranjera a Habitaciones |
| Reservaciones | Fecha_Entrada | date | Fecha de check-in |
| Reservaciones | Fecha_Salida | date | Fecha de check-out |
| Reservaciones | Monto_Anticipo | decimal(10,2) | Anticipo pagado al reservar |
| Reservaciones | Forma_Pago | nvarchar(30) | Tarjeta, Efectivo, Transferencia |
| Reservaciones | Estado | nvarchar(30) | Pendiente, Confirmada, Cancelada |
| Estadias | ID_Estadia | int | Llave primaria |
| Estadias | ID_Reservacion | int | Llave extranjera a Reservaciones |
| Estadias | ID_Habitacion | int | Llave extranjera a Habitaciones |
| Estadias | Fecha_Check_In | date | Fecha y hora exacta de entrada |
| Estadias | Fecha_Check_Out | date | Fecha y hora de salida |
| Estadias | Monto_Total | decimal(10,2) | Monto final calculado |
| Estadias | Metodo_Pago | nvarchar(30) | Tarjeta, Efectivo, Transferencia |
| Estadias | Forma_Settlement | nvarchar(30) | Cómo se liquida con el hotel |
| Estadias | Estado | nvarchar(30) | Check-in, Check-out, Facturado |
| Pedidos_RoomService | ID_Pedido | int | Llave primaria |
| Pedidos_RoomService | ID_Estadia | int | Llave extranjera a Estadias |
| Pedidos_RoomService | Articulo | nvarchar(100) | Nombre del alimento/servicio |
| Pedidos_RoomService | Cantidad | int | Cantidad solicitada |
| Pedidos_RoomService | Precio_Unitario | decimal(10,2) | Precio por unidad |
| Pedidos_RoomService | Monto_Total | decimal(10,2) | Cantidad × Precio_Unitario |
| Pedidos_RoomService | Metodo_Pago | nvarchar(30) | Tarjeta, Efectivo |
| Pedidos_RoomService | Estado | nvarchar(30) | Pendiente, Preparando, Entregado, Cancelado |
| Pedidos_RoomService | Fecha_Pedido | datetime | Cuándo se realizó el pedido |
| Servicios | ID_Servicio | int | Llave primaria |
| Servicios | Nombre | nvarchar(100) | Nombre del servicio |
| Servicios | Descripción | nvarchar(255) | Descripción detallada |
| Servicios | Precio | decimal(10,2) | Precio del servicio |
| Servicios | Categoria | nvarchar(50) | Desayuno, Almuerzo, Cenas |
| Tipos_Habitacion | ID_Tipo | int | Llave primaria |
| Tipos_Habitacion | Nombre | nvarchar(50) | Nombre del tipo |
| Tipos_Habitacion | Descripción | nvarchar(255) | Descripción detallada |
| Tipos_Habitacion | Factor_Tarifa | decimal(5,2) | Multiplicador del precio base |
| Facturas | ID_Factura | int | Llave primaria |
| Facturas | ID_Estadia | int | Llave extranjera a Estadias |
| Facturas | Subtotal | decimal(10,2) | Monto antes de impuestos |
| Facturas | Impuesto | decimal(10,2) | Impuesto aplicable (IVA) |
| Facturas | Total | decimal(10,2) | Monto total a pagar |
| Facturas | Metodo_Pago | nvarchar(30) | Cómo se pagó |
| Facturas | Fecha_Emisión | datetime | Cuándo se emitió la factura |
| Facturas | Estado | nvarchar(30) | Pendiente, Paga, Cancelada |
| Auditor_Eventos | ID_Evento | int | Llave primaria |
| Auditor_Eventos | ID_Usuario | int | Quién ejecutó la acción |
| Auditor_Eventos | Tabla_Afectada | nvarchar(50) | Nombre de la tabla modificada |
| Auditor_Eventos | Registro_ID | int | ID del registro afectado |
| Auditor_Eventos | Accion | nvarchar(10) | INSERT, UPDATE, DELETE |
| Auditor_Eventos | Cambios | json | JSON con valores modificados |
| Auditor_Eventos | Fecha_Evento | datetime | Cuándo ocurrió el evento |
---
## Publicación en IIS Local y Despliegue Móvil (APK)
1. Publicar API: `dotnet publish Hotel_API\Hotel_API.csproj -c Release -o C:\inetpub\wwwroot\Hotel_API` y crear sitio en IIS con AppPool sin código administrado en puerto `5069`.
2. Generar APK Android: configurar `apiUrl: 'http://192.168.18.5:5069/api'` en `environment.prod.ts`, ejecutar `npx ng build --configuration production`, `npx cap sync android` y `.\gradlew assembleDebug`.
3. Pagos móviles: `POST /api/Pagos` habilitado para el rol `Huesped`; al cubrir el 30 % de anticipo, `PagoLN` confirma la reservación automáticamente.
