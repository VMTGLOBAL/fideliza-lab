# Deprati.Web (Blazor Server)

- Cada página hereda de `PaginaBase` (`@inherits PaginaBase`) y carga sus datos sobrescribiendo `CargarAsync`, no `OnInitializedAsync`.
- Las acciones que llaman a la API van dentro de `Ejecutar(...)` de `PaginaBase`, que deja el `ErrorApi` en `Error`; no escribas try/catch propio.
- La API se llama solo con métodos de `ApiCliente` (inyectado como `Api`); no inyectes `HttpClient` en componentes.
- Usa como modelo de vista las entidades de `Deprati.Dominio` que devuelve `ApiCliente`; no crees clases de vista paralelas.
- Montos y fechas se muestran con `Formato.Dinero`, `Formato.Fecha` y `Formato.FechaHora`, no con `ToString()` directo.
