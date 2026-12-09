namespace Deprati.Dominio;

/// <summary>
/// Puerto de persistencia de las tarjetas de regalo emitidas. Lo implementa la infraestructura
/// (hoy <c>RepositorioTarjetasRegaloEf</c> en la API); el Dominio solo conoce esta interfaz.
/// </summary>
public interface IRepositorioTarjetasRegalo
{
    /// <summary>La app no tiene inicio de sesión: siempre opera con el primer cliente (el de ejemplo).</summary>
    Task<Cliente> ObtenerClienteDemoAsync();

    /// <summary>Lista las tarjetas emitidas, de la más reciente (mayor Id) a la más antigua.</summary>
    Task<List<TarjetaRegalo>> ListarAsync();

    /// <summary>Guarda la tarjeta emitida en una sola operación.</summary>
    Task GuardarAsync(TarjetaRegalo tarjeta);
}
