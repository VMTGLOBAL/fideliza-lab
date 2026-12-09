using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioTarjetasRegalo"/>. Las consultas son las mismas que antes
/// hacían los endpoints: el listado se lee sin tracking y la tarjeta nueva se agrega y se guarda de una vez.
/// </summary>
public class RepositorioTarjetasRegaloEf(DepratiDbContext db) : IRepositorioTarjetasRegalo
{
    // La app no tiene inicio de sesión: siempre opera con el cliente de ejemplo sembrado.
    public Task<Cliente> ObtenerClienteDemoAsync() => db.Clientes.OrderBy(c => c.Id).FirstAsync();

    public Task<List<TarjetaRegalo>> ListarAsync() =>
        db.TarjetasRegalo.AsNoTracking().OrderByDescending(t => t.Id).ToListAsync();

    public async Task GuardarAsync(TarjetaRegalo tarjeta)
    {
        db.TarjetasRegalo.Add(tarjeta);
        await db.SaveChangesAsync();
    }
}
