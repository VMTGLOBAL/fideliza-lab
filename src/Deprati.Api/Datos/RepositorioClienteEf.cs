using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioCliente"/>. Las consultas son las mismas que antes
/// hacían los endpoints: el cliente y la tarjeta se leen con tracking porque el servicio los modifica;
/// los movimientos se leen sin tracking porque solo se muestran.
/// </summary>
public class RepositorioClienteEf(DepratiDbContext db) : IRepositorioCliente
{
    // La app no tiene inicio de sesión: siempre opera con el cliente de ejemplo sembrado.
    public Task<Cliente> ObtenerClienteDemoAsync() => db.Clientes.OrderBy(c => c.Id).FirstAsync();

    public Task<int> ContarNotificacionesNuevasAsync() => db.Notificaciones.CountAsync(n => n.Nueva);

    public async Task<IReadOnlyList<MovimientoSaldo>> ListarMovimientosAsync() =>
        await db.Movimientos.AsNoTracking().OrderByDescending(m => m.Id).ToListAsync();

    public Task<TarjetaRegalo?> BuscarTarjetaRegaloAsync(string codigo) =>
        db.TarjetasRegalo.FirstOrDefaultAsync(t => t.Codigo == codigo);

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();
}
