using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioCatalogo"/>. Las consultas son las mismas que antes
/// hacían los endpoints: todo se lee sin tracking y el texto se compara con <c>EF.Functions.Like</c> en minúsculas.
/// </summary>
public class RepositorioCatalogoEf(DepratiDbContext db) : IRepositorioCatalogo
{
    public Task<List<Categoria>> ListarCategoriasAsync() =>
        db.Categorias.AsNoTracking().OrderBy(c => c.Id).ToListAsync();

    public Task<List<Marca>> ListarMarcasAsync() =>
        db.Marcas.AsNoTracking().OrderBy(m => m.Nombre).ToListAsync();

    public Task<List<Producto>> ListarProductosAsync(string? categoria, string? marca, string? q)
    {
        var consulta = db.Productos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(categoria)) consulta = consulta.Where(p => p.Categoria == categoria);
        consulta = consulta.PorMarca(marca);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var patron = $"%{q.Trim().ToLower()}%";
            consulta = consulta.Where(p => EF.Functions.Like(p.Nombre.ToLower(), patron) || EF.Functions.Like(p.Marca.ToLower(), patron));
        }
        // Primero los productos reales del sitio y después los de ejemplo.
        return consulta.OrderBy(p => p.EsDemo).ThenBy(p => p.Nombre).ToListAsync();
    }

    public Task<Producto?> BuscarProductoAsync(string sku) =>
        db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Sku == sku);

    public Task<List<Local>> ListarLocalesAsync(string? q)
    {
        var consulta = db.Locales.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var patron = $"%{q.Trim().ToLower()}%";
            consulta = consulta.Where(l => EF.Functions.Like(l.Nombre.ToLower(), patron) || EF.Functions.Like(l.Ciudad.ToLower(), patron));
        }
        return consulta.OrderBy(l => l.Id).ToListAsync();
    }
}
