---
paths:
  - "tests/**"
---
# Pruebas

- Una clase `<Unidad>Pruebas` por cada clase probada (`CalculadoraEnvioPruebas`, `LectorCsvPruebas`).
- El nombre del método enuncia la regla en español separada por guiones bajos (`Carga_liviana_cobra_base_hasta_5_kg_...`).
- Para el mismo caso con varios valores, usa `[Theory]` con `[InlineData]`, no varios `[Fact]` copiados.
- Usa solo `Assert` de xUnit; no hay Moq ni FluentAssertions en el proyecto.
- Las pruebas ejercitan el Dominio sin base de datos ni HTTP.
