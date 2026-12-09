using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioPedidos"/>. Las consultas son las mismas que antes
/// hacía el endpoint: los productos se leen sin tracking; la tienda, el cupón y el cliente sí con tracking,
/// porque el servicio los modifica (cupón usado, saldo y puntos) y se guardan junto con el pedido.
/// </summary>
public class RepositorioPedidosEf(DepratiDbContext db) : IRepositorioPedidos
{
    // La app no tiene inicio de sesión: siempre opera con el cliente de ejemplo sembrado.
    public Task<Cliente> ObtenerClienteDemoAsync() => db.Clientes.OrderBy(c => c.Id).FirstAsync();

    public Task<Producto?> BuscarProductoAsync(string sku) =>
        db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Sku == sku);

    public Task<Local?> BuscarLocalAsync(int id) => db.Locales.FirstOrDefaultAsync(l => l.Id == id);

    public Task<Cupon?> BuscarCuponAsync(string codigo) => db.Cupones.FirstOrDefaultAsync(c => c.Codigo == codigo);

    public async Task GuardarAsync(Pedido pedido)
    {
        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync();
    }
}
