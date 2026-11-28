# Pasos sugeridos para completar la app Deprati

## Qué le falta al proyecto

- Autenticación y registro de clientes (hoy `ClienteDemo()` devuelve siempre el mismo cliente)
- Autorización por rol (cliente / administrador)
- Migraciones de EF Core (hoy se usa `EnsureCreated()`)
- Base de datos de producción probada (SQL Server o PostgreSQL)
- Cadena de conexión y secretos fuera del código (variables de entorno / User Secrets)
- Carrito persistido en base de datos (hoy vive en memoria por pestaña)
- Pasarela de pagos real o simulada
- Envío de correos (confirmación de pedido, recuperación de clave)
- Panel de administración (productos, stock, cupones, pedidos)
- Gestión de inventario y stock real
- Validación de entradas y manejo de errores centralizado
- Registro de logs y auditoría
- Pruebas de integración de la API y de la base de datos
- Paginación, búsqueda y filtros en el servidor
- Documentación de la API (Swagger / OpenAPI)
- Contenedores (Docker) y despliegue
- Pipeline de CI/CD

## Pasos adicionales propuestos para el taller

1. Migrar de `EnsureCreated()` a migraciones de EF Core
2. Cambiar de SQLite a SQL Server o PostgreSQL
3. Mover la cadena de conexión a User Secrets / variables de entorno
4. Agregar registro e inicio de sesión (ASP.NET Core Identity o JWT)
5. Reemplazar `ClienteDemo()` por el cliente autenticado
6. Persistir el carrito en la base de datos
7. Agregar historial de pedidos por cliente
8. Crear un panel de administración básico
9. Agregar control de stock al crear pedidos
10. Agregar paginación y búsqueda en el catálogo
11. Documentar la API con Swagger
12. Escribir pruebas de integración de la API
13. Agregar logs estructurados (Serilog)
14. Crear un `Dockerfile` y `docker-compose` (API + Web + base de datos)
15. Configurar un pipeline de CI con GitHub Actions
