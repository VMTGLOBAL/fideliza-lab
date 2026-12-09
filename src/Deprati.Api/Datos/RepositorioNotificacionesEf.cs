using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioNotificaciones"/>. Las consultas son las mismas que antes
/// hacían los endpoints: lectura sin tracking y actualización/borrado directos en la base con ExecuteUpdate/ExecuteDelete.
/// </summary>
public class RepositorioNotificacionesEf(DepratiDbContext db) : IRepositorioNotificaciones
{
    public Task<List<Notificacion>> ListarAsync() =>
        db.Notificaciones.AsNoTracking().OrderBy(n => n.Id).ToListAsync();

    public async Task MarcarLeidasAsync() =>
        await db.Notificaciones.Where(n => n.Nueva).ExecuteUpdateAsync(s => s.SetProperty(n => n.Nueva, false));

    public async Task<bool> EliminarAsync(int id) =>
        await db.Notificaciones.Where(n => n.Id == id).ExecuteDeleteAsync() > 0;
}
