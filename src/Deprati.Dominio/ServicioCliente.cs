using Deprati.Dominio.Contratos;

namespace Deprati.Dominio;

/// <summary>
/// Casos de uso del cliente: consultar su resumen y movimientos, recargar saldo y canjear tarjetas de regalo.
/// Pide y guarda los datos a través del puerto <see cref="IRepositorioCliente"/>.
/// </summary>
public class ServicioCliente(IRepositorioCliente repositorio)
{
    /// <summary>Arma el resumen del cliente: saldos, puntos, nivel actual y siguiente, y notificaciones nuevas.</summary>
    public async Task<ResumenCliente> ObtenerResumenAsync()
    {
        var cliente = await repositorio.ObtenerClienteDemoAsync();
        var nuevas = await repositorio.ContarNotificacionesNuevasAsync();
        return new ResumenCliente(cliente.Nombre, cliente.CodigoCliente, cliente.SaldoPrepago, cliente.SaldoGanado,
            cliente.SaldoTotal, cliente.Puntos, ProgramaNiveles.NivelDe(cliente.Puntos), ProgramaNiveles.Siguiente(cliente.Puntos),
            ProgramaNiveles.PuntosParaSiguiente(cliente.Puntos), nuevas);
    }

    /// <summary>Lista los movimientos de saldo, del más reciente al más antiguo.</summary>
    public Task<IReadOnlyList<MovimientoSaldo>> ListarMovimientosAsync() => repositorio.ListarMovimientosAsync();

    /// <summary>Suma el monto al saldo prepago si está dentro del rango permitido y guarda el movimiento.</summary>
    public async Task<MovimientoSaldo> RecargarAsync(SolicitudRecarga solicitud, DateTime fecha)
    {
        var cliente = await repositorio.ObtenerClienteDemoAsync();
        var movimiento = cliente.Recargar(solicitud.Monto, fecha);
        await repositorio.GuardarCambiosAsync();
        return movimiento;
    }

    /// <summary>Canjea una tarjeta de regalo por saldo prepago. Falla si el código no existe o la tarjeta ya fue canjeada.</summary>
    public async Task<MovimientoSaldo> CanjearTarjetaAsync(SolicitudCanjeTarjeta solicitud, DateTime fecha)
    {
        var codigo = solicitud.Codigo?.Trim().ToUpperInvariant() ?? "";
        var tarjeta = await repositorio.BuscarTarjetaRegaloAsync(codigo)
            ?? throw new ErrorDominio("No existe una tarjeta de regalo con ese código.");
        var cliente = await repositorio.ObtenerClienteDemoAsync();
        var movimiento = cliente.RecargarConTarjeta(tarjeta, fecha);
        await repositorio.GuardarCambiosAsync();
        return movimiento;
    }
}
