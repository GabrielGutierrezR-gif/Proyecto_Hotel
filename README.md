# Sistema de Gestión Hotelera (Proyecto 2 - Programación V)

Solución integral para la administración operativa de un hotel, compuesta por una API REST en .NET 8, una aplicación web administrativa en Angular y una aplicación móvil en Ionic/Angular conectadas a SQL Server.

## Estructura de la Solución

- `BD/`: Scripts de creación de esquema, procedimientos almacenados, vistas, triggers y datos semilla.
- `Hotel_API/`: Web API RESTful en ASP.NET Core 8 con autenticación JWT, Refresh Token y Swagger (`http://localhost:5069`).
- `Hotel_Dominio/`: Entidades, DTOs e interfaces de lógica de negocio.
- `Hotel_AccesoDatos/`: Contexto de Entity Framework Core y repositorios.
- `Hotel_LogicaNegocio/`: Implementación de reglas de negocio, validaciones y auditoría.
- `Hotel_Utilitarios/`: Clases auxiliares de respuesta estándar y paginación.
- `Hotel_Web/`: Panel administrativo web en Angular (`http://localhost:4200`).
- `Hotel_Mobil/`: Aplicación móvil híbrida en Ionic/Angular (`http://localhost:8100`).
- `docs/`: Documentación técnica, diccionario de datos, manual de usuario y plan de pruebas.
- `Hotel_API_Postman_Collection.json`: Colección de pruebas automatizadas de endpoints.

## Puesta en Marcha

1. **Base de Datos**: Ejecutar en orden los scripts de la carpeta `BD/` en SQL Server y verificar `DefaultConnection` en `Hotel_API/appsettings.json`.
2. **Backend (`Hotel_API`)**: Ejecutar `dotnet run --project Hotel_API` (disponible en `http://localhost:5069/swagger`).
3. **Panel Web (`Hotel_Web`)**: Ejecutar `npm install` y `npx ng serve --port 4200` dentro de `Hotel_Web`.
4. **App Móvil (`Hotel_Mobil`)**: Ejecutar `npm install` y `npx ng serve --port 8100` dentro de `Hotel_Mobil`.

## Credenciales de Prueba

| Rol | Usuario | Contraseña |
| :--- | :--- | :--- |
| Administrador | `admin` | `Hotel123*` |