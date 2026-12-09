namespace Deprati.Dominio;

/// <summary>
/// Casos de uso de las notificaciones del cliente: listarlas, marcarlas como leídas y eliminar una.
/// Depende solo del puerto <see cref="IRepositorioNotificaciones"/>.
/// </summary>
public class ServicioNotificaciones(IRepositorioNotificaciones repositorio)
{
    /// <summary>Todas las notificaciones, ordenadas por Id.</summary>
    public Task<List<Notificacion>> ListarAsync() => repositorio.ListarAsync();

    /// <summary>Marca como leídas todas las notificaciones nuevas.</summary>
    public Task MarcarLeidasAsync() => repositorio.MarcarLeidasAsync();

    /// <summary>Elimina la notificación; devuelve <c>false</c> si no existe (el endpoint lo traduce a 404).</summary>
    public Task<bool> EliminarAsync(int id) => repositorio.EliminarAsync(id);
}
