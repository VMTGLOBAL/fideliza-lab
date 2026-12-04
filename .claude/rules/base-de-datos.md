---
paths:
  - "src/Deprati.Api/Datos/**"
  - "src/Deprati.Api/appsettings*.json"
---
# Base de datos

- Objetivo: cada repositorio de `Datos/` implementa un puerto del Dominio (`RepositorioPedidos : IRepositorioPedidos`).
- Objetivo: `DepratiDbContext` solo se usa dentro de `Datos/`; fuera de ahí se inyecta el puerto.
- El motor se elige con `BaseDeDatos:Proveedor` (`Sqlite`, `SqlServer`, `PostgreSql`) y la cadena de `ConnectionStrings` del mismo nombre. Solo `DepratiDbContext.Configurar` nombra proveedores.
- Para guardar, modifica entidades con tracking y llama a `SaveChanges`/`SaveChangesAsync` una vez por operación.
- Las fechas se guardan en UTC: `DateTime.UtcNow`, o `DateTime.SpecifyKind(..., DateTimeKind.Utc)` al leer las semillas.
