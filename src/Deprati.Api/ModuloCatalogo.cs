using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesitan las consultas del catálogo.</summary>
public static class ModuloCatalogo
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioCatalogo"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloCatalogo(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioCatalogo, RepositorioCatalogoEf>();
        servicios.AddScoped<ServicioCatalogo>();
        return servicios;
    }
}
