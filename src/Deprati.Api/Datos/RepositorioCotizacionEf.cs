using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioCotizacion"/>. Las consultas son las mismas que antes
/// hacía el endpoint de cotizar: los productos se leen sin tracking; la tienda y el cupón, como en <c>CargarPedido</c>.
/// </summary>
public class RepositorioCotizacionEf(DepratiDbContext db) : IRepositorioCotizacion
{
    public Task<Producto?> BuscarProductoAsync(string sku) =>
        db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Sku == sku);

    public Task<Local?> BuscarLocalAsync(int id) => db.Locales.FirstOrDefaultAsync(l => l.Id == id);

    public Task<Cupon?> BuscarCuponAsync(string codigo) => db.Cupones.FirstOrDefaultAsync(c => c.Codigo == codigo);
}
