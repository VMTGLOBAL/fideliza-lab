# Deprati.Dominio

- IMPORTANTE: este proyecto no referencia EF Core, ASP.NET ni `HttpClient`; el csproj queda sin `PackageReference`. Lo que necesite persistencia o red se pide a través de un puerto.
- Objetivo: los puertos son interfaces del dominio llamadas `I<Concepto>`, por ejemplo `IRepositorioPedidos`.
- Las entidades validan sus propias reglas en sus métodos (`Cupon.Aplicar`, `Cliente.Pagar`), no en quien las llama.
- La fecha llega como parámetro `DateTime fecha`; no uses `DateTime.Now` ni `DateTime.UtcNow` aquí.
- Dinero en `decimal`, redondeado con `Math.Round(valor, 2, MidpointRounding.AwayFromZero)`.
- Los cálculos puros sin dependencias son clases `static` (`CalculadoraEnvio`, `ProgramaNiveles`).
- Las propiedades de entidad se declaran `{ get; set; }` con valor por defecto `""` o `[]`.
