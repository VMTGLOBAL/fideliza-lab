namespace Deprati.Dominio;

/// <summary>
/// Puerto de persistencia de los casos de uso del cliente (resumen, movimientos, recargas y canje de tarjetas).
/// Lo implementa la infraestructura (hoy <c>RepositorioClienteEf</c> en la API); el Dominio solo conoce esta interfaz.
/// </summary>
public interface IRepositorioCliente
{
    /// <summary>La app no tiene inicio de sesión: siempre opera con el primer cliente (el de ejemplo). Se entrega con seguimiento de cambios.</summary>
    Task<Cliente> ObtenerClienteDemoAsync();

    /// <summary>Cuenta las notificaciones que el cliente todavía no ha leído.</summary>
    Task<int> ContarNotificacionesNuevasAsync();

    /// <summary>Lista los movimientos de saldo, del más reciente al más antiguo.</summary>
    Task<IReadOnlyList<MovimientoSaldo>> ListarMovimientosAsync();

    /// <summary>Busca la tarjeta por su código ya normalizado (sin espacios en los extremos y en mayúsculas). Se entrega con seguimiento de cambios.</summary>
    Task<TarjetaRegalo?> BuscarTarjetaRegaloAsync(string codigo);

    /// <summary>Guarda en una sola operación los cambios que el servicio hizo al cliente y a la tarjeta.</summary>
    Task GuardarCambiosAsync();
}
