---
paths:
  - "src/Deprati.Api/Datos/**"
  - "src/Deprati.Api/appsettings*.json"
---
# Base de datos

- Objetivo: cada repositorio de `Datos/` implementa un puerto del Dominio (`RepositorioPedidosEf : IRepositorioPedidos`; el sufijo `Ef` nombra la tecnología del adaptador).
- Objetivo: `DepratiDbContext` solo se usa dentro de `Datos/`; fuera de ahí se inyecta el puerto.
- El motor se elige con `BaseDeDatos:Proveedor` (`Sqlite`, `SqlServer`, `PostgreSql`) y la cadena de `ConnectionStrings` del mismo nombre, salvo que `BaseDeDatos:Conexion` indique otro nombre. Solo `DepratiDbContext.Configurar` nombra proveedores.
- El esquema lo crea `DepratiDbContext.CrearEsquema` al arrancar y nunca borra tablas ni datos: solo crea las tablas que faltan (`SqlState` 42P01) y deja pasar cualquier otro error.
- Para guardar, modifica entidades con tracking y llama a `SaveChanges`/`SaveChangesAsync` una vez por operación.
- Las fechas se guardan en UTC: `DateTime.UtcNow`, o `DateTime.SpecifyKind(..., DateTimeKind.Utc)` al leer las semillas.
