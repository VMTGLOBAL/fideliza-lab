# Plan: flujo de Pedidos hacia arquitectura hexagonal

Estado: **solo planificado, nada implementado.** Marca la checklist del final a medida que se avance.

## Contexto
Hoy `POST /api/pedidos` (`src/Deprati.Api/Program.cs:156-164`) usa `DepratiDbContext` directamente: la función local `CargarPedido` (`Program.cs:171-195`) busca productos, tienda y cupón; `ClienteDemo` (`Program.cs:169`) carga el cliente; luego llama a `ServicioPedidos.Crear` (estática, pura, `src/Deprati.Dominio/Pedidos.cs:53`) y guarda con `db.Pedidos.Add` + `SaveChangesAsync`. La orquestación vive en el endpoint y depende de EF Core, contra las reglas de `src/Deprati.Dominio/CLAUDE.md` (persistencia vía puerto `I<Concepto>`, sin EF en el Dominio, fecha por parámetro), `.claude/rules/backend.md` (dependencias por constructor tipadas como interfaz; el endpoint solo traduce HTTP) y `.claude/rules/base-de-datos.md` (`DbContext` solo dentro de `Datos/`).

Nota: el «punto 5 de la exploración» no estaba disponible al planificar (se limpió el contexto); el plan se basa en el código actual y en esas reglas. Si el punto 5 pedía algo distinto, se ajusta.

Resultado esperado: el caso de uso «crear pedido» vive en `ServicioPedidos` (Dominio), depende solo de `IRepositorioPedidos`; EF queda en un adaptador en `Datos/`; la respuesta HTTP no cambia.

## Decisiones clave
- **`ServicioPedidos` pasa de `static class` a `class` con constructor primario `(IRepositorioPedidos repositorio)`**, pero **conserva como `static`** `CantidadMaximaPorLinea`, `Crear(...)` y `ResolverEntrega(...)`. Así no se rompen las pruebas existentes (`ReglasDeNegocioPruebas.cs:194-297`), ni la Web (`ProductoDetalle.razor:60`, `EstadoCarrito.cs:48`), ni `/pedidos/cotizar` (`Program.cs:149`). `Crear` es el cálculo puro; el nuevo método de instancia es la orquestación.
- **Nuevo método de instancia** `Task<Pedido> CrearAsync(SolicitudPedido solicitud, DateTime fecha)`: replica `CargarPedido` + `ClienteDemo` + `Crear` + guardar, **en el mismo orden** (productos línea a línea → tienda → cupón → cliente → `Crear` → guardar), con **los mismos mensajes** de `ErrorDominio`. La fecha llega por parámetro (el endpoint pasa `DateTime.UtcNow`).
- **Puerto con lo mínimo que necesita ese caso de uso:**
  ```csharp
  public interface IRepositorioPedidos
  {
      Task<Cliente> ObtenerClienteDemoAsync();
      Task<Producto?> BuscarProductoAsync(string sku);
      Task<Local?> BuscarLocalAsync(int id);
      Task<Cupon?> BuscarCuponAsync(string codigo);   // código ya normalizado (Trim + ToUpperInvariant) por el servicio
      Task GuardarAsync(Pedido pedido);                // agrega el pedido y guarda todo en un solo SaveChanges
  }
  ```
  No se agrega `ListarAsync` (GET /pedidos) ni nada para `cotizar`: fuera de alcance.
- **El adaptador replica exactamente las consultas actuales**: productos con `AsNoTracking`; tienda, cupón y cliente **con tracking** (el cupón se marca `Usado`, el cliente cambia saldo/puntos y agrega movimientos); `GuardarAsync` = `Pedidos.Add` + **un** `SaveChangesAsync` (atomicidad igual que hoy). Devuelve la misma instancia, por eso `Id`/`PedidoId` de la respuesta quedan poblados como antes.
- `/pedidos/cotizar` sigue usando `CargarPedido` con `DbContext` (no se toca; queda como deuda anotada).

## Archivos y orden

| # | Archivo | Cambio |
|---|---------|--------|
| 0 | `plan/refactor-pedidos-hexagonal.md` (nuevo) | Este archivo. |
| 1 | `src/Deprati.Dominio/IRepositorioPedidos.cs` (nuevo) | Puerto de arriba, namespace `Deprati.Dominio`. Solo BCL (`Task`). |
| 2 | `src/Deprati.Dominio/Pedidos.cs` | `ServicioPedidos`: `public class ServicioPedidos(IRepositorioPedidos repositorio)`; conserva estáticos; agrega `CrearAsync` con métodos privados `CargarLineasAsync`, `CargarLocalAsync`, `CargarCuponAsync` (≤30 líneas cada uno, `backend.md`). `using Deprati.Dominio.Contratos;` para `SolicitudPedido`. |
| 3 | `tests/Deprati.Pruebas/RepositorioPedidosEnMemoria.cs` (nuevo) | Doble de prueba que implementa `IRepositorioPedidos` con listas; expone `Guardados` para afirmar. Sin EF, sin Moq. |
| 4 | `tests/Deprati.Pruebas/ReglasDeNegocioPruebas.cs` | En `ServicioPedidosPruebas` (sin modificar ninguna prueba existente), agregar p. ej. `CrearAsync_carga_datos_del_repositorio_cobra_y_guarda_el_pedido` y un `[Theory]` `CrearAsync_rechaza_sku_tienda_o_cupon_inexistentes` que verifica los mismos mensajes que hoy y que no se guardó nada. Reutiliza `ClienteDemo()`, `Blusa()`, `Tienda`, `Hoy`. |
| 5 | `tests/Deprati.Pruebas/ArquitecturaPruebas.cs` (nuevo) | Clase `ArquitecturaPruebas`, `[Fact] Dominio_no_referencia_Entity_Framework_Core`: `typeof(ServicioPedidos).Assembly.GetReferencedAssemblies()` → `Assert.DoesNotContain(..., a => a.Name!.StartsWith("Microsoft.EntityFrameworkCore"))`. Sin paquetes nuevos. |
| 6 | `src/Deprati.Api/Datos/RepositorioPedidosEf.cs` (nuevo) | `public class RepositorioPedidosEf(DepratiDbContext db) : IRepositorioPedidos`, con las consultas copiadas de `Program.cs:169-192`. |
| 7 | `src/Deprati.Api/ModuloPedidos.cs` (nuevo) | `public static class ModuloPedidos { public static IServiceCollection AddModuloPedidos(this IServiceCollection servicios) }` → `AddScoped<IRepositorioPedidos, RepositorioPedidosEf>()` + `AddScoped<ServicioPedidos>()` (scoped porque el `DbContext` lo es). |
| 8 | `src/Deprati.Api/Program.cs` | Tras `AddDbContext` (línea 10): `builder.Services.AddModuloPedidos();`. El endpoint queda: `api.MapPost("/pedidos", (SolicitudPedido solicitud, ServicioPedidos servicio) => servicio.CrearAsync(solicitud, DateTime.UtcNow));`. `CargarPedido` y `ClienteDemo` se quedan (los usan cotizar y otros endpoints). |

Orden de capas del `CLAUDE.md` raíz: Dominio (1-2) → pruebas del Dominio (3-5) → adaptador y registro en Api (6-8). No hay cambios en `Contratos.cs`, `ApiCliente` ni Web: el contrato HTTP no cambia.

## Verificación por paso
- **Antes de empezar (línea base):** levantar la API con una SQLite aislada en el scratchpad (no toca `deprati.db` ni el PostgreSQL de Supabase de user-secrets):
  `dotnet run --project src/Deprati.Api -- --urls http://localhost:5081 --BaseDeDatos:Proveedor Sqlite --BaseDeDatos:Conexion Sqlite --ConnectionStrings:Sqlite "Data Source=<scratchpad>/antes.db"`
  y guardar las respuestas (código + JSON) de: un pedido válido con retiro y saldo; uno a domicilio con cupón; SKU inexistente; cupón inexistente; tienda inexistente; carrito vacío; saldo insuficiente. Correr `dotnet test` y anotar el total de pruebas.
- **Pasos 1-2:** `dotnet build` y `dotnet test` → mismas pruebas en verde (las estáticas siguen igual).
- **Pasos 3-5:** `dotnet test --filter "FullyQualifiedName~ServicioPedidosPruebas|FullyQualifiedName~ArquitecturaPruebas"` en verde; total = línea base + nuevas. Comprobar que la de arquitectura falla si se agrega temporalmente un `PackageReference` de EF al Dominio (y revertir).
- **Pasos 6-8:** `dotnet build`; repetir las mismas solicitudes con una base nueva `despues.db` y comparar con la línea base: mismo código HTTP, mismos campos y valores, ignorando solo `numero`, `fecha` e `id` (dependen de la hora). Revisar con `grep` que `DepratiDbContext` no aparece en el endpoint de POST.
- **Cierre:** skill `verificar` y agente `revisor-calidad` antes del commit.

## Checklist
- [x] 0. Crear `plan/refactor-pedidos-hexagonal.md`
- [x] Línea base: respuestas de POST /api/pedidos guardadas y total de pruebas anotado (60 pruebas en verde)
  - SQLite aislada: 9 casos en `scratchpad/antes-respuestas.txt` (referencia)
  - **PostgreSQL (decisión de la usuaria):** 9 casos en `scratchpad/pg-antes-respuestas.txt`, corridos contra la API del 5080. Estado previo en `scratchpad/pg-antes-estado-*.json`
- [x] Restaurar PostgreSQL: **no se restaura** (decisión de la usuaria: «deja los datos y agrega los nuevos»). Los pedidos del "después" se suman a los del "antes".
  - Consecuencia para el "después": `BIENVENIDA10` ya está usado y `VERANO20` venció (2026-10-31). Se usará `MODA15` (mínimo $50, 3 blusas = $71.97) en el caso 08 y una recarga de saldo antes del caso 01. La comparación es por estructura y reglas (códigos HTTP, mensajes, campos y cálculos), no por valores absolutos de saldo.
- [x] 1. Puerto `IRepositorioPedidos` en Dominio
- [x] 2. `ServicioPedidos` con constructor y `CrearAsync` (estáticos intactos)
- [x] 3. `RepositorioPedidosEnMemoria` en pruebas
- [x] 4. Pruebas de `CrearAsync` en `ServicioPedidosPruebas`
- [x] 5. `ArquitecturaPruebas` con `GetReferencedAssemblies`
- [x] 6. Adaptador `RepositorioPedidosEf` en `Datos/`
- [x] 7. `AddModuloPedidos` en `ModuloPedidos.cs`
- [x] 8. `Program.cs`: una línea de registro y endpoint delgado
- [x] Comparación antes/después idéntica (salvo número y fecha)
  - [x] SQLite: 9 casos + estado final, 41 líneas, IDÉNTICO
  - [x] PostgreSQL: 17 comprobaciones OK (recarga $50 + 9 casos; `MODA15` con 3 blusas en el caso 08). El primer intento falló con 53300 «too many connections» y se resolvió al detener la API del 5080
- [ ] `dotnet test` en verde, `verificar` y `revisor-calidad` sin hallazgos bloqueantes

## Alcance acordado
Primero solo Pedidos. Criterio acotado: `DepratiDbContext` no aparece en `ServicioPedidos`, en el endpoint `POST /pedidos` ni en el Dominio. El resto de endpoints de `Program.cs` queda para una segunda etapa.

## Fuera de alcance (deuda anotada)
- `/pedidos/cotizar` y `GET /pedidos` siguen con `DbContext`.
- `ServicioPedidos.Crear` sigue pasando de 30 líneas (`backend.md`).
