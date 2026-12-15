# Manual de Usuario

## Guía Paso a Paso para Operar el Panel Web (Hotel_Web)

### Por Rol: Administrador

1. **Acceso Inicial**
   - Navegar a `http://localhost:4200`
   - Ingresar credenciales: usuario `admin`, contraseña `Hotel123*`
   - El panel carga el dashboard principal con estadísticas generales

2. **Gestión de Usuarios**
   - Menú lateral: Usuarios → Listar
   - Ver tabla con todos los usuarios y roles
   - Botón "Agregar Usuario" para crear nuevo registro
   - Asignar rol: Administrador, Recepcionista, Restaurante o Huésped
   - Editar/Eliminar usuarios existentes

3. **Gestión de Habitaciones**
   - Menú lateral: Habitaciones → Catálogo
   - Ver todas las habitaciones con su estado y tipo
   - Agregar nueva habitación: definir número, tipo, piso, precio
   - Actualizar estado: Disponible ↔ Ocupada ↔ Mantenimiento
   - Modificar precio o capacidad según sea necesario

4. **Consultar Reservaciones**
   - Menú lateral: Reservaciones → Listar
   - Filtrar por estado (Pendiente, Confirmada, Cancelada, Completa)
   - Filtrar por fecha de entrada/salida
   - Ver detalles completos de cada reservación

5. **Procesar Check-In y Check-Out**
   - Desde el listado de reservaciones, seleccionar una reservación activa
   - Botón "Check-In": asignar habitación, registrar fecha/hora
   - Botón "Check-Out": calcular total, generar factura, actualizar estados

6. **Gestión de Reportes**
   - Menú lateral: Reportes → Seleccionar tipo
   - Reservaciones por fecha: rango de fechas para análisis
   - Facturación total: resumen de ingresos por período
   - Exportar datos a CSV/Excel para análisis externo

### Por Rol: Recepcionista

1. **Login** con credenciales `recepcionista` / `Hotel123*`
2. **Panel simplificado** sin opciones de configuración global
3. **Nueva Reservación**: Capturar datos del cliente, fechas, tipo de habitación
4. **Consultar Disponibilidad**: Filtrar habitaciones por fecha y tipo
5. **Check-In/Check-Out** de huéspedes en estadía actual
6. **Gestión de Clientes**: Consultar y actualizar datos del cliente

### Por Rol: Restaurante

1. **Login** con credenciales `restaurante` / `Hotel123*`
2. **Ver Pedidos de Room Service**: Pendientes, Preparando, Entregados
3. **Nuevo Pedido**: Registrar pedido de cliente de una estancia activa
4. **Actualizar Estado**: Mover pedido de Pendiente → Preparando → Entregado
5. **Ver Catálogo de Servicios**: Menús y precios predefinidos

---

## Guía Paso a Paso para Operar la App Móvil (Hotel_Mobil)

### 1. Inicio de Sesión

1. Abrir la aplicación Ionic en el dispositivo móvil
2. Pantalla de login con campos: Usuario/Email y Contraseña
3. Ingresar credenciales (misma base que el panel web)
4. Presionar "Iniciar Sesión"
5. Al éxito, se guardan el token y rol en almacenamiento seguro

### 2. Consulta y Filtrado de Habitaciones

1. Desde el home, acceder a "Habitaciones"
2. Usar filtros: tipo de habitación (Simple/Doble/Suite), rango de fechas
3. Ver lista de habitaciones disponibles con foto, precio y características
4. Deslizar para ver más detalles o tocar para seleccionar

### 3. Realizar Reservaciones

1. Seleccionar habitación deseada
2. Definir fecha de entrada y salida
3. Confirmar los datos del cliente (o crear nuevo cliente)
4. Seleccionar forma de pago (Tarjeta, Efectivo, Transferencia)
5. Confirmar reservación - recibirá confirmación con número de reservación

### 4. Pedidos de Room Service

1. Desde la pantalla de perfil o estadía activa, acceder a "Room Service"
2. Seleccionar artículo del catálogo (Desayuno, Almuerzo, Cenas, etc.)
3. Ingresar cantidad deseada
4. Revisar precio total antes de confirmar
5. Enviar pedido - se cargará a la estadía actual

### 5. Perfil de Usuario

1. Acceder a la sección "Perfil" desde el menú lateral
2. Ver información personal: nombre, documento, contacto
3. Ver historial de reservaciones pasadas
4. Ver estado de pedidos actual y históricos
5. Cerrar sesión desde la opción del menú

---

## Flujo Completo de Estadía (Check-In → Room Service → Check-Out)

1. **Búsqueda y Reservación**: Huésped busca habitación, selecciona fechas y realiza reservación
2. **Check-In**: Al llegar, recepcionista procesa check-in, asigna habitación, actualiza estado
3. **Durante la Estadía**: Huésped puede solicitar room service en cualquier momento
4. **Pedidos Continuos**: Cada pedido se carga al total de la estancia
5. **Check-Out**: Al finalizar, se calcula el total (habitación + room service + impuestos), se genera factura y se cierra la cuenta
---
## Pago en Línea desde la Aplicación Móvil (Hotel_Mobil)
1. Ingresar a la pestaña **Reservas** con la cuenta del huésped y pulsar **Pagar Anticipo (30 %)** o **Pagar Total**.
2. Elegir **Tarjeta** o **Transferencia / SINPE Móvil** y confirmar; el saldo se actualiza y la reserva pasa a **Confirmada** en web y móvil.
