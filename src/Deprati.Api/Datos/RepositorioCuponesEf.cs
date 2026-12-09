using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

/// <summary>
/// Adaptador de EF Core para el puerto <see cref="IRepositorioCupones"/>. La consulta es la misma que antes
/// hacía el endpoint: lectura sin tracking, ordenada por Id.
/// </summary>
public class RepositorioCuponesEf(DepratiDbContext db) : IRepositorioCupones
{
    public Task<List<Cupon>> ListarAsync() => db.Cupones.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
}
