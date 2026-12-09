using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioCotizacion"/>: guarda todo en listas, sin base de datos.
/// Las listas se llenan desde la prueba. El puerto es de solo lectura, así que no hay nada que persistir.
/// </summary>
public class RepositorioCotizacionEnMemoria : IRepositorioCotizacion
{
    public List<Producto> Productos { get; } = [];
    public List<Local> Locales { get; } = [];
    public List<Cupon> Cupones { get; } = [];

    public Task<Producto?> BuscarProductoAsync(string sku) =>
        Task.FromResult(Productos.FirstOrDefault(p => p.Sku == sku));

    public Task<Local?> BuscarLocalAsync(int id) =>
        Task.FromResult(Locales.FirstOrDefault(l => l.Id == id));

    public Task<Cupon?> BuscarCuponAsync(string codigo) =>
        Task.FromResult(Cupones.FirstOrDefault(c => c.Codigo == codigo));
}
