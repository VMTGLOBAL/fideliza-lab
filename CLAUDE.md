# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Prototipo de app de clientes de Deprati (.NET 10). No es una app oficial, no procesa pagos ni envía correos. El README.md tiene la tabla de qué datos son reales y cuáles de ejemplo, y la lista de endpoints; consúltalo antes de tocar datos o rutas.

## Comandos

Requiere el SDK de .NET 10. Desde la raíz del repositorio (PowerShell), en dos terminales:

```powershell
dotnet run --project src/Deprati.Api    # API en http://localhost:5080
dotnet run --project src/Deprati.Web    # Blazor en http://localhost:5090
dotnet test                             # todas las pruebas (xUnit)
dotnet test --filter "FullyQualifiedName~NombreDeLaPrueba"   # una sola prueba
```

Si el 5080 está ocupado: `dotnet run --project src/Deprati.Api -- --urls http://localhost:5081` y `dotnet run --project src/Deprati.Web -- --Api:UrlBase http://localhost:5081`.

No hay linter configurado.

## Arquitectura

Solución `Deprati.slnx` con cuatro proyectos:

- **`src/Deprati.Dominio`**: biblioteca sin paquetes NuGet con entidades **y reglas de negocio** (`Cliente`, `Pedidos`/`ServicioPedidos`, `ProgramaNiveles`, `CalculadoraEnvio`, `TarjetaRegalo`, cupones). Los contratos de la API (`Contratos.cs`: `SolicitudPedido`, `CotizacionPedido`, `RespuestaError`, etc.) también viven aquí y los comparten API y Web. Las reglas rotas lanzan `ErrorDominio`.
- **`src/Deprati.Api`**: Minimal API con todos los endpoints en un solo `Program.cs`, bajo el grupo `/api`. Un endpoint filter convierte `ErrorDominio` en `400 { "mensaje": ... }`. Los endpoints son delgados: cargan entidades con EF Core y delegan en el dominio (p. ej. `ServicioPedidos.Crear`, `cliente.Recargar`).
- **`src/Deprati.Web`**: Blazor Web App con render interactivo de servidor. `Servicios/ApiCliente.cs` es el único punto de acceso a la API (HttpClient tipado); convierte fallos HTTP/conexión en `ErrorApi`, y `PaginaBase` (clase base de las páginas) los captura en `Error` vía `Ejecutar(...)`. `EstadoCarrito` es scoped: un carrito por circuito Blazor (pestaña). El mismo archivo define `Formato` (dinero con punto decimal, fechas UTC→locales).
- **`tests/Deprati.Pruebas`**: xUnit sobre las reglas del dominio (`ReglasDeNegocioPruebas`, `UtilidadesPruebas`).

### Puntos que requieren leer varios archivos

- **Sin autenticación**: la API siempre opera con el primer `Cliente` sembrado (`ClienteDemo` en `Program.cs`).
- **Persistencia**: EF Core con proveedor elegido por `BaseDeDatos:Proveedor` (`Sqlite` | `SqlServer` | `PostgreSql`) en `appsettings.json`, configurado en `DepratiDbContext.Configurar`. Solo SQLite está probado. Usa `EnsureCreated()` (sin migraciones): cambiar el modelo exige borrar `src/Deprati.Api/deprati.db` para resembrar.
- **Datos semilla**: `Sembrador` carga `data/` (JSON y `productos.csv`, ruta en `Semilla:Ruta`) solo si no hay clientes. Las claves en los archivos de `data/` son snake_case (`es_demo`, `precio_anterior`...). Los registros con `es_demo=true` son inventados y la UI los marca "Demo".
- **Flujo de pedido**: `CargarPedido` (API) arma líneas/entrega/cupón → `ServicioPedidos.ResolverEntrega` (retiro en tienda vs. domicilio con `CalculadoraEnvio`) → `Crear` valida todo antes de mutar al cliente, cobra (saldo ganado primero, luego prepago), suma puntos/saldo ganado según `ProgramaNiveles` y marca el cupón como usado. `/pedidos/cotizar` reutiliza la misma lógica sin persistir.
- Las fechas se guardan en UTC; el idioma de código, mensajes y UI es español.
- Las imágenes de productos se enlazan desde deprati.com.ec y no deben copiarse al repositorio (términos del sitio).
