namespace Deprati.Dominio;

/// <summary>
/// Puerto de lectura de cupones. Lo implementa la infraestructura (hoy <c>RepositorioCuponesEf</c> en la API);
/// el Dominio solo conoce esta interfaz.
/// </summary>
public interface IRepositorioCupones
{
    /// <summary>Devuelve todos los cupones, solo para lectura (sin tracking), ordenados por <see cref="Cupon.Id"/>.</summary>
    Task<List<Cupon>> ListarAsync();
}
