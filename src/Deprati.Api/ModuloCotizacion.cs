using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesita el caso de uso «cotizar pedido».</summary>
public static class ModuloCotizacion
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioCotizacion"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloCotizacion(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioCotizacion, RepositorioCotizacionEf>();
        servicios.AddScoped<ServicioCotizacion>();
        return servicios;
    }
}
