using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesitan las notificaciones.</summary>
public static class ModuloNotificaciones
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioNotificaciones"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloNotificaciones(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioNotificaciones, RepositorioNotificacionesEf>();
        servicios.AddScoped<ServicioNotificaciones>();
        return servicios;
    }
}
