using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesita el caso de uso «tarjetas de regalo».</summary>
public static class ModuloTarjetasRegalo
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioTarjetasRegalo"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloTarjetasRegalo(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioTarjetasRegalo, RepositorioTarjetasRegaloEf>();
        servicios.AddScoped<ServicioTarjetasRegalo>();
        return servicios;
    }
}
