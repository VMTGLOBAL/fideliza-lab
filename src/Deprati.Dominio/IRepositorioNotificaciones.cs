namespace Deprati.Dominio;

/// <summary>
/// Puerto de persistencia de las notificaciones del cliente. Lo implementa la infraestructura
/// (hoy <c>RepositorioNotificacionesEf</c> en la API); el Dominio solo conoce esta interfaz.
/// </summary>
public interface IRepositorioNotificaciones
{
    /// <summary>Devuelve todas las notificaciones ordenadas por <see cref="Notificacion.Id"/>.</summary>
    Task<List<Notificacion>> ListarAsync();

    /// <summary>Marca como leídas (<see cref="Notificacion.Nueva"/> en falso) todas las notificaciones nuevas.</summary>
    Task MarcarLeidasAsync();

    /// <summary>Elimina la notificación indicada; devuelve <c>true</c> si existía y se borró, <c>false</c> si no.</summary>
    Task<bool> EliminarAsync(int id);
}
