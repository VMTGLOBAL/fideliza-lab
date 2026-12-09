using Deprati.Dominio.Contratos;

namespace Deprati.Dominio;

/// <summary>
/// Caso de uso «tarjetas de regalo»: listar las emitidas y emitir una nueva.
/// Pide sus datos al puerto <see cref="IRepositorioTarjetasRegalo"/>; las reglas viven en <see cref="TarjetaRegalo.Emitir"/>.
/// </summary>
public class ServicioTarjetasRegalo(IRepositorioTarjetasRegalo repositorio)
{
    /// <summary>Devuelve las tarjetas emitidas, de mayor a menor Id.</summary>
    public Task<List<TarjetaRegalo>> ListarAsync() => repositorio.ListarAsync();

    /// <summary>
    /// Emite una tarjeta para el cliente de ejemplo y la guarda. El código y la fecha llegan por parámetro
    /// para que el Dominio no dependa del azar ni del reloj. Si una regla se rompe se lanza
    /// <see cref="ErrorDominio"/> y no se guarda nada.
    /// </summary>
    public async Task<TarjetaRegalo> EmitirAsync(SolicitudTarjetaRegalo solicitud, string codigo, DateTime fecha)
    {
        var cliente = await repositorio.ObtenerClienteDemoAsync();
        var tarjeta = TarjetaRegalo.Emitir(cliente.Id, solicitud.Estilo, solicitud.Monto, solicitud.NombreDestinatario,
            solicitud.CorreoDestinatario, solicitud.Mensaje, codigo, fecha);
        await repositorio.GuardarAsync(tarjeta);
        return tarjeta;
    }
}
