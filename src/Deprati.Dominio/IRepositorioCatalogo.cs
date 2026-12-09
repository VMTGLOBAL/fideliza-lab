namespace Deprati.Dominio;

/// <summary>
/// Puerto de lectura del catálogo (categorías, marcas, productos y tiendas). Lo implementa la infraestructura
/// (hoy <c>RepositorioCatalogoEf</c> en la API); el Dominio solo conoce esta interfaz.
/// </summary>
public interface IRepositorioCatalogo
{
    /// <summary>Todas las categorías, ordenadas por su identificador.</summary>
    Task<List<Categoria>> ListarCategoriasAsync();

    /// <summary>Todas las marcas, ordenadas por nombre.</summary>
    Task<List<Marca>> ListarMarcasAsync();

    /// <summary>
    /// Productos filtrados por categoría exacta, marca (sin distinguir mayúsculas) y texto contenido en el nombre o la marca.
    /// Un filtro nulo o en blanco no se aplica. Primero van los productos reales del sitio y después los de ejemplo, cada grupo por nombre.
    /// </summary>
    Task<List<Producto>> ListarProductosAsync(string? categoria, string? marca, string? q);

    /// <summary>Devuelve el producto con ese SKU, o <c>null</c> si no existe.</summary>
    Task<Producto?> BuscarProductoAsync(string sku);

    /// <summary>Tiendas cuyo nombre o ciudad contiene el texto (sin distinguir mayúsculas), ordenadas por identificador. Sin texto, todas.</summary>
    Task<List<Local>> ListarLocalesAsync(string? q);
}
