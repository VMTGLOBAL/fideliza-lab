---
paths:
  - "src/Deprati.Api/**/*.cs"
  - "src/Deprati.Dominio/**/*.cs"
---
# Backend: código limpio y SOLID

- Una regla de negocio rota se lanza como `ErrorDominio` con un mensaje en español para el usuario; el filtro de `/api` la convierte en 400. No devuelvas `Results.BadRequest` a mano.
- Objetivo: las dependencias llegan por el constructor y su tipo es una interfaz, no una clase concreta ni `DepratiDbContext`.
- Objetivo: un servicio por caso de uso (crear pedido, recargar saldo, canjear tarjeta); el endpoint solo traduce HTTP y llama al servicio.
- Objetivo: no hagas `new` de un servicio dentro de otro servicio; recibe su interfaz por constructor. Los cálculos `static` puros del Dominio están exentos.
- Objetivo: métodos de 30 líneas como máximo; si crecen, extrae métodos privados que nombren la regla. Hoy `ServicioPedidos.Crear` no lo cumple.
