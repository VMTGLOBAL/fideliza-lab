namespace Deprati.Dominio;

/// <summary>Caso de uso «listar cupones»: pide los cupones al puerto <see cref="IRepositorioCupones"/>.</summary>
public class ServicioCupones(IRepositorioCupones repositorio)
{
    /// <summary>Devuelve los cupones en el orden que entrega el repositorio (por Id).</summary>
    public Task<List<Cupon>> ListarAsync() => repositorio.ListarAsync();
}
