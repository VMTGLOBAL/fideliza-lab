using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesitan el saldo y las recargas del cliente.</summary>
public static class ModuloCliente
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioCliente"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloCliente(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioCliente, RepositorioClienteEf>();
        servicios.AddScoped<ServicioCliente>();
        return servicios;
    }
}
