# Plan de Pruebas y Validación Funcional

## 1. Pruebas de Seguridad y Control de Acceso

| ID | Endpoint / Módulo | Caso de Prueba | Resultado Esperado | Estado |
| :--- | :--- | :--- | :--- | :--- |
| PR-01 | `POST /api/auth/login` | Inicio de sesión con credenciales válidas | Código `200 OK` y entrega de `accessToken` y `refreshToken` | Aprobado |
| PR-02 | `GET /api/habitaciones` | Petición sin encabezado `Authorization` | Código `401 Unauthorized` | Aprobado |
| PR-03 | `POST /api/habitaciones` | Petición con token de rol sin privilegios de administración | Código `403 Forbidden` | Aprobado |
| PR-04 | `POST /api/auth/refresh` | Renovación de sesión con `refreshToken` válido | Código `200 OK` con nuevo par de tokens | Aprobado |

## 2. Pruebas de Reglas de Negocio

| ID | Endpoint / Módulo | Caso de Prueba | Resultado Esperado | Estado |
| :--- | :--- | :--- | :--- | :--- |
| PR-05 | `POST /api/reservaciones` | Registro de reservación con fechas disponibles | Código `201 Created` y reservación registrada | Aprobado |
| PR-06 | `POST /api/reservaciones` | Intento de reserva en habitación ya ocupada en esas fechas | Código `400 Bad Request` con mensaje de traslape | Aprobado |
| PR-07 | `POST /api/reservaciones` | Fecha de salida anterior o igual a la fecha de entrada | Código `400 Bad Request` por rango inválido | Aprobado |
| PR-08 | `PATCH /api/habitaciones/{id}/estado` | Cambio de estado de habitación a `EnLimpieza` | Actualización persistida en SQL Server y bitácora | Aprobado |

## 3. Pruebas de Integración (Web y Móvil)

| ID | Flujo Evaluado | Pasos Ejecutados | Resultado Esperado | Estado |
| :--- | :--- | :--- | :--- | :--- |
| PR-09 | Ciclo de estadía completo | Login -> Reserva -> Check-In -> Pedido Restaurante -> Check-Out -> Pago | Factura generada con el total de noches más consumos y habitación liberada | Aprobado |
| PR-10 | Consulta móvil de habitaciones | Acceso a `/tabs/habitaciones` con token JWT en `Hotel_Mobil` | Listado de habitaciones cargadas desde SQL Server con filtros operativos | Aprobado |
| PR-11 | Pedido móvil a habitación | Selección de platillo desde `/tabs/restaurante` y envío | Registro exitoso en `/api/pedidos` | Aprobado |
| PR-12 | Pago en línea desde app móvil | Registro de anticipo (30 %) con rol `Huesped` en `POST /api/Pagos` | Pago aplicado, saldo actualizado y cambio automático a `Confirmada` | Aprobado |
