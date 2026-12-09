using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesita el caso de uso «listar cupones».</summary>
public static class ModuloCupones
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioCupones"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloCupones(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioCupones, RepositorioCuponesEf>();
        servicios.AddScoped<ServicioCupones>();
        return servicios;
    }
}
