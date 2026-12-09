using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioCupones"/>: guarda los cupones en una lista, sin base de datos.
/// <see cref="ListarAsync"/> los devuelve tal cual se agregaron; el orden por Id lo garantiza el adaptador real, no el doble.
/// </summary>
public class RepositorioCuponesEnMemoria : IRepositorioCupones
{
    public List<Cupon> Cupones { get; } = [];

    public Task<List<Cupon>> ListarAsync() => Task.FromResult(Cupones.ToList());
}
