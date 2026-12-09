using Deprati.Api.Datos;
using Deprati.Dominio;

namespace Deprati.Api;

/// <summary>Registro en la inyección de dependencias de todo lo que necesita el caso de uso «crear pedido».</summary>
public static class ModuloPedidos
{
    /// <summary>
    /// Conecta el puerto <see cref="IRepositorioPedidos"/> con su adaptador de EF Core y registra el servicio.
    /// Ambos van como Scoped, igual que el contexto de base de datos, para compartir la misma unidad de trabajo por solicitud.
    /// </summary>
    public static IServiceCollection AddModuloPedidos(this IServiceCollection servicios)
    {
        servicios.AddScoped<IRepositorioPedidos, RepositorioPedidosEf>();
        servicios.AddScoped<ServicioPedidos>();
        return servicios;
    }
}
