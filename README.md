# Sistema de Gestión Hotelera (Proyecto_Hotel)

Plataforma integral para la administración operativa de un hotel y autoservicio de huéspedes, compuesta por una API RESTful en **.NET 10**, una base de datos relacional en **SQL Server**, un panel administrativo web en **Angular** y una aplicación móvil híbrida en **Ionic / Angular** compilable a **Android (APK)**.

## Estructura de la Solución

- `BD/`: Scripts de creación de esquema, procedimientos almacenados, vistas, triggers y datos semilla.
- `Hotel_API/`: Web API RESTful en ASP.NET Core (.NET 10) con autenticación JWT, Refresh Token, RBAC, auditoría y Swagger (`http://localhost:5069/swagger`).
- `Hotel_Dominio/`: Entidades, DTOs e interfaces de lógica de negocio.
- `Hotel_AccesoDatos/`: Contexto de Entity Framework Core y repositorios.
- `Hotel_LogicaNegocio/`: Implementación de reglas de negocio, validaciones y bitácora de auditoría.
- `Hotel_Utilitarios/`: Clases auxiliares de respuesta estándar y paginación.
- `Hotel_Web/`: Panel administrativo web en Angular (`http://localhost:4200`).
- `Hotel_Mobil/`: Aplicación móvil híbrida en Ionic/Angular (`http://localhost:53067` y proyecto nativo `android/` para APK).
- `docs/`: Documentación técnica, diccionario de datos, manual de usuario y plan de pruebas.
- `Hotel_API_Postman_Collection.json`: Colección de pruebas automatizadas de endpoints (incluye flujos y validación 401/403).

## Documentación Técnica y Manuales

- [Arquitectura del Sistema y Diagrama Entidad-Relación (DER)](./docs/01_Arquitectura_y_DER.md)
- [Manual Técnico, Diccionario de Datos, IIS y Despliegue APK](./docs/02_Manual_Tecnico_y_API.md)
- [Manual de Usuario (Web Administrativa y App Móvil)](./docs/03_Manual_de_Usuario.md)
- [Plan de Pruebas y Matriz de Validación E2E](./docs/04_Plan_de_Pruebas.md)

## Puesta en Marcha Local

1. **Base de Datos**: Ejecutar en orden los scripts de la carpeta `BD/` en SQL Server (`.\SQLEXPRESS`) y verificar `DefaultConnection` en `Hotel_API/appsettings.json`.
2. **Backend (`Hotel_API`)**: Ejecutar `dotnet run --project Hotel_API\Hotel_API.csproj --urls "http://0.0.0.0:5069"` o publicar en **IIS Local** en el puerto `5069` (`http://localhost:5069/swagger`).
3. **Panel Web (`Hotel_Web`)**: Ejecutar `npm install` y `npx ng serve --port 4200` dentro de `Hotel_Web`.
4. **App Móvil (`Hotel_Mobil`)**: Ejecutar `npm install` y `npx ng serve --port 53067` dentro de `Hotel_Mobil`, o compilar el APK desde `Hotel_Mobil/android`.

## Credenciales de Prueba

| Rol | Usuario | Contraseña |
| :--- | :--- | :--- |
| Administrador | `admin` | `Hotel123*` |