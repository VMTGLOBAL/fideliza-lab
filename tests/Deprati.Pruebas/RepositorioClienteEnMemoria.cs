using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioCliente"/>: guarda todo en listas, sin base de datos.
/// <see cref="VecesGuardado"/> cuenta las llamadas a <see cref="GuardarCambiosAsync"/> para comprobar si hubo persistencia.
/// </summary>
public class RepositorioClienteEnMemoria(Cliente cliente) : IRepositorioCliente
{
    public List<TarjetaRegalo> Tarjetas { get; } = [];
    public List<MovimientoSaldo> Movimientos { get; } = [];
    public int NotificacionesNuevas { get; set; }
    public int VecesGuardado { get; private set; }

    public Task<Cliente> ObtenerClienteDemoAsync() => Task.FromResult(cliente);

    public Task<int> ContarNotificacionesNuevasAsync() => Task.FromResult(NotificacionesNuevas);

    public Task<IReadOnlyList<MovimientoSaldo>> ListarMovimientosAsync() =>
        Task.FromResult<IReadOnlyList<MovimientoSaldo>>(Movimientos.OrderByDescending(m => m.Id).ToList());

    public Task<TarjetaRegalo?> BuscarTarjetaRegaloAsync(string codigo) =>
        Task.FromResult(Tarjetas.FirstOrDefault(t => t.Codigo == codigo));

    public Task GuardarCambiosAsync()
    {
        VecesGuardado++;
        return Task.CompletedTask;
    }
}
