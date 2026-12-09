namespace Deprati.Dominio;

/// <summary>
/// Puerto de persistencia del caso de uso «crear pedido». Lo implementa la infraestructura
/// (hoy <c>RepositorioPedidosEf</c> en la API); el Dominio solo conoce esta interfaz.
/// </summary>
public interface IRepositorioPedidos
{
    /// <summary>La app no tiene inicio de sesión: siempre opera con el primer cliente (el de ejemplo).</summary>
    Task<Cliente> ObtenerClienteDemoAsync();

    Task<Producto?> BuscarProductoAsync(string sku);

    Task<Local?> BuscarLocalAsync(int id);

    /// <summary>Busca el cupón por su código ya normalizado (sin espacios y en mayúsculas).</summary>
    Task<Cupon?> BuscarCuponAsync(string codigo);

    /// <summary>
    /// Guarda el pedido junto con los cambios que el servicio hizo al cliente y al cupón,
    /// todo en una sola operación.
    /// </summary>
    Task GuardarAsync(Pedido pedido);
}
