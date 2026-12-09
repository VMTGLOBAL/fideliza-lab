using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioPedidos"/>: guarda todo en listas, sin base de datos.
/// Las listas se llenan desde la prueba; <see cref="Guardados"/> permite comprobar qué pedidos se persistieron.
/// </summary>
public class RepositorioPedidosEnMemoria(Cliente cliente) : IRepositorioPedidos
{
    public List<Producto> Productos { get; } = [];
    public List<Local> Locales { get; } = [];
    public List<Cupon> Cupones { get; } = [];
    public List<Pedido> Guardados { get; } = [];

    public Task<Cliente> ObtenerClienteDemoAsync() => Task.FromResult(cliente);

    public Task<Producto?> BuscarProductoAsync(string sku) =>
        Task.FromResult(Productos.FirstOrDefault(p => p.Sku == sku));

    public Task<Local?> BuscarLocalAsync(int id) =>
        Task.FromResult(Locales.FirstOrDefault(l => l.Id == id));

    public Task<Cupon?> BuscarCuponAsync(string codigo) =>
        Task.FromResult(Cupones.FirstOrDefault(c => c.Codigo == codigo));

    public Task GuardarAsync(Pedido pedido)
    {
        Guardados.Add(pedido);
        return Task.CompletedTask;
    }
}
