using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioNotificaciones"/>: guarda todo en una lista, sin base de datos.
/// La lista <see cref="Notificaciones"/> se llena desde la prueba y refleja los cambios que hace el servicio.
/// </summary>
public class RepositorioNotificacionesEnMemoria : IRepositorioNotificaciones
{
    public List<Notificacion> Notificaciones { get; } = [];

    public Task<List<Notificacion>> ListarAsync() =>
        Task.FromResult(Notificaciones.OrderBy(n => n.Id).ToList());

    public Task MarcarLeidasAsync()
    {
        foreach (var notificacion in Notificaciones.Where(n => n.Nueva))
            notificacion.Nueva = false;
        return Task.CompletedTask;
    }

    public Task<bool> EliminarAsync(int id) =>
        Task.FromResult(Notificaciones.RemoveAll(n => n.Id == id) > 0);
}
