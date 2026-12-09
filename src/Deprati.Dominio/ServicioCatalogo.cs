namespace Deprati.Dominio;

/// <summary>
/// Casos de uso de lectura del catálogo. Pide los datos al puerto <see cref="IRepositorioCatalogo"/>;
/// no conoce EF Core ni HTTP.
/// </summary>
public class ServicioCatalogo(IRepositorioCatalogo repositorio)
{
    public Task<List<Categoria>> ListarCategoriasAsync() => repositorio.ListarCategoriasAsync();

    public Task<List<Marca>> ListarMarcasAsync() => repositorio.ListarMarcasAsync();

    public Task<List<Producto>> ListarProductosAsync(string? categoria, string? marca, string? q) =>
        repositorio.ListarProductosAsync(categoria, marca, q);

    /// <summary>
    /// Devuelve el producto o <c>null</c> si no existe; quien llama (el endpoint) decide cómo informar
    /// «No existe el producto {sku}.».
    /// </summary>
    public Task<Producto?> ObtenerProductoAsync(string sku) => repositorio.BuscarProductoAsync(sku);

    public Task<List<Local>> ListarLocalesAsync(string? q) => repositorio.ListarLocalesAsync(q);
}
