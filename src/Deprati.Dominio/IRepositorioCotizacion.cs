namespace Deprati.Dominio;

/// <summary>
/// Puerto de lectura del caso de uso «cotizar pedido». Lo implementa la infraestructura
/// (hoy <c>RepositorioCotizacionEf</c> en la API); el Dominio solo conoce esta interfaz.
/// Cotizar nunca modifica datos: este puerto no tiene operaciones de escritura.
/// </summary>
public interface IRepositorioCotizacion
{
    /// <summary>Busca el producto por su SKU, solo para lectura (sin seguimiento de cambios).</summary>
    Task<Producto?> BuscarProductoAsync(string sku);

    /// <summary>Busca la tienda de retiro por su identificador.</summary>
    Task<Local?> BuscarLocalAsync(int id);

    /// <summary>Busca el cupón por su código ya normalizado (sin espacios y en mayúsculas).</summary>
    Task<Cupon?> BuscarCuponAsync(string codigo);
}
