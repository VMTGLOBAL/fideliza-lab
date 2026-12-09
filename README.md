# App Deprati (prototipo)

Prototipo de una app de clientes para Deprati, con las pantallas del modelo de diseño original
(Inicio, Status, Cupones, Locales, Notificaciones, saldo prepago, tarjeta de regalo,
retiro en tienda o entrega a domicilio y código de barras) más un catálogo con carrito.

No es una aplicación oficial de Almacenes De Prati S.A. No procesa pagos ni envía correos.

## Stack

| Parte | Tecnología |
|---|---|
| Dominio | `src/Deprati.Dominio`: biblioteca C# sin paquetes NuGet |
| Backend | `src/Deprati.Api`: ASP.NET Core Minimal API en http://localhost:5080 |
| Persistencia | Entity Framework Core 10 (SQLite por defecto; SQL Server y PostgreSQL por configuración) |
| Frontend | `src/Deprati.Web`: Blazor Web App con renderizado interactivo de servidor en http://localhost:5090, CSS propio |
| Pruebas | `tests/Deprati.Pruebas`: xUnit |
| Datos semilla | `data/` (JSON y CSV) |

Requiere el SDK de .NET 10.

## Ejecutar

En dos terminales de PowerShell, desde la raíz del repositorio:

```powershell
dotnet run --project src/Deprati.Api    # API en http://localhost:5080
dotnet run --project src/Deprati.Web    # app en http://localhost:5090
```

Si el puerto 5080 está ocupado por otra API, usa otros puertos:

```powershell
dotnet run --project src/Deprati.Api -- --urls http://localhost:5081
dotnet run --project src/Deprati.Web -- --Api:UrlBase http://localhost:5081
```

Pruebas:

```powershell
dotnet test
```

## Base de datos

La API crea la base y carga `data/` en el primer arranque. Para volver a sembrar con SQLite,
detén la API y borra `src/Deprati.Api/deprati.db`.

El motor se elige en `src/Deprati.Api/appsettings.json`:

```json
"BaseDeDatos": { "Proveedor": "Sqlite" }
```

Valores válidos: `Sqlite`, `SqlServer` y `PostgreSql`. Cada uno usa la cadena de conexión
con su mismo nombre en `ConnectionStrings`, salvo que `BaseDeDatos:Conexion` indique otro
nombre. SQLite y PostgreSQL (Supabase) se han ejecutado; SQL Server está configurado pero
sin probar contra un servidor real.

### PostgreSQL (servidor compartido)

Las contraseñas no van en `appsettings.json`: se guardan en user-secrets, que solo se carga
en `Development` y no se versiona.

```powershell
dotnet user-secrets set "ConnectionStrings:PostgreSql" "Host=<host>;Port=5432;Database=<base>;Username=<usuario>;Password=<clave>;SSL Mode=Require;Search Path=<esquema>" --project src/Deprati.Api
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Deprati.Api
```

- Si la cadena tiene otro nombre (por ejemplo `ConnectionStrings:facilitador`), añade
  `dotnet user-secrets set "BaseDeDatos:Conexion" "facilitador" --project src/Deprati.Api`.
- Supabase: usa el pooler en modo sesión (usuario `<usuario>.<ref>`), no el host directo `db.<ref>.supabase.co`, que solo tiene IPv6.
- Si la base ya tiene tablas ajenas (como `auth` y `storage` en Supabase), `EnsureCreated`
  no crea nada; `DepratiDbContext.CrearEsquema` crea entonces las tablas de la app en el
  primer esquema de `Search Path`. Sin `Search Path` irían a `public`.
- Cada persona necesita su propio esquema o base: la app opera con un único cliente de
  ejemplo, así que compartirlo mezclaría saldos y pedidos.
- Para resembrar en PostgreSQL no basta con borrar `deprati.db`: hay que borrar las tablas
  de tu esquema (o su base) con la API detenida.
- Para volver a SQLite: `dotnet user-secrets remove "BaseDeDatos:Proveedor" --project src/Deprati.Api`.

## Datos: qué es real y qué es de ejemplo

Los datos reales se extrajeron de deprati.com.ec el 2026-11-28.

| Dato | Origen |
|---|---|
| Colores, tipografía y radios (`wwwroot/app.css`) | Sitio de Deprati. El verde de éxito es un complemento: el sitio no define uno |
| Categorías, marcas y promociones | Sitio de Deprati |
| Tarifas y tiempos de entrega, exclusiones de retiro en tienda | Preguntas frecuentes del sitio. El 15 % de IVA es un supuesto |
| 5 productos de Mujeres | Sitio de Deprati |
| 75 productos con marca "Marca demo" (`es_demo=true`) | De ejemplo: nombres y precios inventados |
| Tiendas (`data/locales.json`) | De ejemplo: el sitio bloqueó la extracción |
| Cupones, cliente, niveles y puntos, montos de tarjeta de regalo | De ejemplo: Deprati no publica un programa de puntos ni los montos |

La interfaz marca con "Demo" los productos y tiendas de ejemplo.

Las fotos de productos y banners se enlazan desde deprati.com.ec y no se copian al repositorio:
los términos del sitio prohíben reproducirlas sin autorización escrita. Si una imagen no carga,
la app muestra un texto en su lugar.

## API

Todos los recursos están bajo `/api`. Los errores de reglas de negocio responden 400 con
`{ "mensaje": "..." }`. La app no tiene inicio de sesión: opera con un único cliente de ejemplo.

| Método y ruta | Uso |
|---|---|
| `GET /api/categorias`, `/api/marcas`, `/api/locales?q=` | Catálogos |
| `GET /api/productos?categoria=&q=`, `/api/productos/{sku}` | Productos |
| `GET /api/cliente`, `/api/cliente/movimientos`, `/api/niveles` | Saldo, puntos y nivel |
| `POST /api/cliente/recargas` | Recarga de saldo `{ "monto": 20 }` |
| `POST /api/cliente/recargas/tarjeta-regalo` | Canje `{ "codigo": "TR-..." }` |
| `GET /api/cupones` | Cupones |
| `GET /api/notificaciones`, `POST /api/notificaciones/marcar-leidas`, `DELETE /api/notificaciones/{id}` | Notificaciones |
| `GET /api/tarjetas-regalo/opciones`, `GET` y `POST /api/tarjetas-regalo` | Tarjetas de regalo |
| `POST /api/pedidos/cotizar`, `POST /api/pedidos`, `GET /api/pedidos` | Pedidos |
