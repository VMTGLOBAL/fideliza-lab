namespace Deprati.Dominio;

/// <summary>Filtros puros del catálogo de productos. Funcionan sobre listas en memoria y sobre consultas de la base.</summary>
public static class FiltroProductos
{
    /// <summary>
    /// Deja solo los productos de la marca indicada, sin distinguir mayúsculas ni espacios en los extremos.
    /// Si la marca viene nula o vacía, devuelve la consulta sin filtrar.
    /// </summary>
    public static IQueryable<Producto> PorMarca(this IQueryable<Producto> productos, string? marca)
    {
        if (string.IsNullOrWhiteSpace(marca)) return productos;
        var buscada = marca.Trim().ToLower();
        return productos.Where(p => p.Marca.ToLower() == buscada);
    }
}
