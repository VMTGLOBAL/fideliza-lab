# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Qué es
Prototipo de app de clientes de Deprati en .NET 10 (`Deprati.slnx`). No hay inicio de sesión: opera con un único cliente de ejemplo. No procesa pagos ni envía correos.

## Comandos (PowerShell, desde la raíz)
```powershell
dotnet run --project src/Deprati.Api    # API en http://localhost:5080
dotnet run --project src/Deprati.Web    # Web en http://localhost:5090 (requiere la API)
dotnet test
dotnet test --filter "FullyQualifiedName~CalculadoraEnvioPruebas"   # una clase o prueba
```
Otro puerto: `-- --urls http://localhost:5081` en la API y `-- --Api:UrlBase http://localhost:5081` en la Web.
Resembrar SQLite: detén la API y borra `src/Deprati.Api/deprati.db`.
PostgreSQL: la cadena de conexión (con su contraseña) va en user-secrets (`dotnet user-secrets set ... --project src/Deprati.Api`), nunca en `appsettings.json`; en user-secrets también se activa con `BaseDeDatos:Proveedor`. Detalle en el README.

## Mapa
- `src/Deprati.Dominio`: entidades, reglas de negocio y DTO compartidos (`Contratos.cs`).
- `src/Deprati.Api`: Minimal API (`Program.cs`) y persistencia EF Core (`Datos/`).
- `src/Deprati.Web`: Blazor Server; habla con la API solo por HTTP.
- `tests/Deprati.Pruebas`: xUnit sobre el Dominio.
- `data/`: semillas JSON y CSV que la API carga en el primer arranque.
- Dependencias: Web → Dominio ← Api. Web y Api no se referencian entre sí.

## Arquitectura
- Objetivo: arquitectura hexagonal. `Deprati.Dominio` no depende de infraestructura.
- Hecho para Pedidos: puerto `IRepositorioPedidos` (Dominio), adaptador `RepositorioPedidosEf` (`Api/Datos/`) y registro con `AddModuloPedidos` (`Api/ModuloPedidos.cs`). `ArquitecturaPruebas` vigila que el Dominio no referencie EF Core.
- Pendiente: el resto de endpoints de `Program.cs` (catálogo, cliente, cupones, tarjetas, notificaciones, `cotizar`) sigue usando `DepratiDbContext` directamente; al migrarlos, copia el patrón de Pedidos.

## Cómo trabajamos
- Código, comentarios, mensajes al usuario y documentación en español.
- Una funcionalidad que cruza capas se hace en este orden: regla en Dominio → DTO en `Contratos.cs` → endpoint en Api → método en `ApiCliente` → página en Web.

## Reglas generales
- IMPORTANTE: si una prueba falla, se corrige el código, no la prueba.
- Un dato inventado (producto, tienda) lleva `es_demo=true` en `data/`, para que la interfaz lo marque como «Demo».
- Las imágenes de deprati.com.ec se enlazan por URL; no se descargan al repositorio.
