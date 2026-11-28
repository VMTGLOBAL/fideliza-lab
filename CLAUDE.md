# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Prototipo de app de clientes de Deprati (Ecuador) en .NET 10. El código, los comentarios, los mensajes de error y la interfaz están en español; mantén esa convención. No es una app oficial: no procesa pagos ni envía correos.

## Comandos

Requiere el SDK de .NET 10. Desde la raíz del repositorio:

```powershell
dotnet run --project src/Deprati.Api    # API en http://localhost:5080 (iniciar primero)
dotnet run --project src/Deprati.Web    # Blazor en http://localhost:5090
dotnet test                             # xUnit
dotnet test --filter "FullyQualifiedName~ReglasDeNegocioPruebas"   # una clase o prueba
```

Otros puertos: `dotnet run --project src/Deprati.Api -- --urls http://localhost:5081` y `dotnet run --project src/Deprati.Web -- --Api:UrlBase http://localhost:5081`.

No hay linter ni configuración de formato propia.

## Arquitectura

La solución (`Deprati.slnx`) tiene cuatro proyectos y el flujo de dependencias es `Web → (HTTP) → Api → Dominio`:

- **`src/Deprati.Dominio`**: biblioteca sin paquetes NuGet con entidades y reglas de negocio. Las entidades son clases con comportamiento (`Cliente.Pagar/Recargar/RegistrarCompra`, `TarjetaRegalo.Emitir/Canjear`, `Cupon.Aplicar`) y servicios estáticos (`ServicioPedidos.Crear/ResolverEntrega`, `CalculadoraEnvio`, `ProgramaNiveles`). Las reglas rotas lanzan `ErrorDominio`. `Contratos.cs` define los DTO de solicitud y respuesta compartidos entre API y Web. Aquí vive también `LectorCsv` y `CodigoBarrasItf`.
- **`src/Deprati.Api`**: Minimal API; todos los endpoints están en `Program.cs`, agrupados bajo `/api`. Un `EndpointFilter` convierte `ErrorDominio` en HTTP 400 con `{ "mensaje": "..." }`. Los endpoints cargan entidades con EF Core, delegan la regla al dominio y llaman a `SaveChangesAsync`. `Datos/DepratiDbContext.cs` elige el motor según `BaseDeDatos:Proveedor`; `Datos/Sembrador.cs` carga `data/`.
- **`src/Deprati.Web`**: Blazor Web App con render interactivo de servidor. `Servicios/ApiCliente.cs` es el único punto de acceso a la API (HttpClient tipado): traduce errores HTTP a `ErrorApi`, cuyo mensaje se muestra tal cual al usuario. También contiene `Formato` (dinero, fechas, números SVG). `EstadoCarrito` es `Scoped`, es decir, un carrito en memoria por circuito/pestaña. Las páginas están en `Components/Pages` y heredan de `PaginaBase`.
- **`tests/Deprati.Pruebas`**: xUnit sobre el dominio (reglas de negocio, `LectorCsv`, `CodigoBarrasItf`) y validación de los archivos semilla de `data/`.

Reglas de dominio que atraviesan varios archivos:

- `ServicioPedidos.Crear` valida todo antes de mutar al cliente o al cupón. Con pago por saldo, `Cliente.Pagar` consume primero `SaldoGanado` y luego `SaldoPrepago`; después `RegistrarCompra` suma puntos (1 por cada $10) y saldo ganado según el nivel (`ProgramaNiveles`).
- `/pedidos/cotizar` y `/pedidos` comparten `CargarPedido` y `ResolverEntrega`, así que el precio cotizado y el cobrado salen del mismo cálculo.
- La app no tiene login: `ClienteDemo()` devuelve siempre el primer `Cliente` de la tabla.

## Datos y base de datos

- La base se crea con `EnsureCreated()`, **sin migraciones**. Si cambias el modelo, borra `src/Deprati.Api/deprati.db` para que se cree y siembre de nuevo; el `Sembrador` no hace nada si ya existe algún cliente.
- La ruta de los datos semilla es `Semilla:Ruta` (por defecto `../../data`, relativa a la carpeta del proyecto Api). `data/productos.csv` se lee con `LectorCsv`; el resto son JSON.
- SQLite es el único motor ejecutado. SQL Server y PostgreSQL están configurados en `appsettings.json` pero sin probar.
- Los decimales se guardan con precisión (18,2). Las fechas se guardan en UTC y `Formato` las muestra en hora local.
- Los datos reales (categorías, marcas, promociones, tarifas de envío, 5 productos de Mujeres) vienen de deprati.com.ec; los productos "Marca demo", tiendas, cupones, cliente y niveles son de ejemplo (`es_demo=true`) y la interfaz los marca como "Demo". Las imágenes se enlazan desde el sitio y no se copian al repositorio (sus términos lo prohíben).
- Una prueba exige que `productos.csv` tenga al menos 80 filas, SKU únicos, exactamente 5 filas con `es_demo=false` y descuentos coherentes con los precios. Si editas el CSV, ejecuta `dotnet test`.
