using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioCatalogo"/>: guarda todo en listas, sin base de datos.
/// Imita los filtros del adaptador de EF con <c>Contains</c> sin distinguir mayúsculas.
/// </summary>
public class RepositorioCatalogoEnMemoria : IRepositorioCatalogo
{
    public List<Categoria> Categorias { get; } = [];
    public List<Marca> Marcas { get; } = [];
    public List<Producto> Productos { get; } = [];
    public List<Local> Locales { get; } = [];

    public Task<List<Categoria>> ListarCategoriasAsync() =>
        Task.FromResult(Categorias.OrderBy(c => c.Id, StringComparer.Ordinal).ToList());

    public Task<List<Marca>> ListarMarcasAsync() =>
        Task.FromResult(Marcas.OrderBy(m => m.Nombre, StringComparer.Ordinal).ToList());

    public Task<List<Producto>> ListarProductosAsync(string? categoria, string? marca, string? q)
    {
        IEnumerable<Producto> consulta = Productos;
        if (!string.IsNullOrWhiteSpace(categoria)) consulta = consulta.Where(p => p.Categoria == categoria);
        if (!string.IsNullOrWhiteSpace(marca))
            consulta = consulta.Where(p => string.Equals(p.Marca, marca.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var texto = q.Trim();
            consulta = consulta.Where(p => Contiene(p.Nombre, texto) || Contiene(p.Marca, texto));
        }
        return Task.FromResult(consulta.OrderBy(p => p.EsDemo).ThenBy(p => p.Nombre, StringComparer.Ordinal).ToList());
    }

    public Task<Producto?> BuscarProductoAsync(string sku) =>
        Task.FromResult(Productos.FirstOrDefault(p => p.Sku == sku));

    public Task<List<Local>> ListarLocalesAsync(string? q)
    {
        IEnumerable<Local> consulta = Locales;
        if (!string.IsNullOrWhiteSpace(q))
        {
            var texto = q.Trim();
            consulta = consulta.Where(l => Contiene(l.Nombre, texto) || Contiene(l.Ciudad, texto));
        }
        return Task.FromResult(consulta.OrderBy(l => l.Id).ToList());
    }

    private static bool Contiene(string valor, string texto) => valor.Contains(texto, StringComparison.OrdinalIgnoreCase);
}
