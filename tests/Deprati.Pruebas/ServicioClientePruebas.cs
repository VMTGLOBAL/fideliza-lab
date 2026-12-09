using Deprati.Dominio;
using Deprati.Dominio.Contratos;

namespace Deprati.Pruebas;

public class ServicioClientePruebas
{
    private static readonly DateTime Fecha = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);

    private static Cliente NuevoCliente(decimal saldoPrepago = 0m, int puntos = 0) =>
        new() { Id = 1, Nombre = "Cliente de ejemplo", CodigoCliente = "C-001", SaldoPrepago = saldoPrepago, Puntos = puntos };

    private static TarjetaRegalo NuevaTarjeta(string codigo, decimal monto, bool canjeada = false) =>
        new() { Id = 1, ClienteId = 1, Codigo = codigo, Monto = monto, Canjeada = canjeada };

    private static (ServicioCliente Servicio, RepositorioClienteEnMemoria Repositorio) Preparar(Cliente cliente)
    {
        var repositorio = new RepositorioClienteEnMemoria(cliente);
        return (new ServicioCliente(repositorio), repositorio);
    }

    [Fact]
    public async Task El_resumen_trae_saldos_nivel_y_notificaciones_nuevas()
    {
        var cliente = NuevoCliente(saldoPrepago: 40m, puntos: 10);
        cliente.SaldoGanado = 5m;
        var (servicio, repositorio) = Preparar(cliente);
        repositorio.NotificacionesNuevas = 3;

        var resumen = await servicio.ObtenerResumenAsync();

        Assert.Equal("Cliente de ejemplo", resumen.Nombre);
        Assert.Equal("C-001", resumen.CodigoCliente);
        Assert.Equal(40m, resumen.SaldoPrepago);
        Assert.Equal(5m, resumen.SaldoGanado);
        Assert.Equal(45m, resumen.SaldoTotal);
        Assert.Equal(ProgramaNiveles.NivelDe(10), resumen.NivelActual);
        Assert.Equal(ProgramaNiveles.Siguiente(10), resumen.NivelSiguiente);
        Assert.Equal(ProgramaNiveles.PuntosParaSiguiente(10), resumen.PuntosParaSiguiente);
        Assert.Equal(3, resumen.NotificacionesNuevas);
        Assert.Equal(0, repositorio.VecesGuardado);
    }

    [Fact]
    public async Task Los_movimientos_se_listan_del_mas_reciente_al_mas_antiguo()
    {
        var (servicio, repositorio) = Preparar(NuevoCliente());
        repositorio.Movimientos.Add(new MovimientoSaldo { Id = 1, Detalle = "primero" });
        repositorio.Movimientos.Add(new MovimientoSaldo { Id = 3, Detalle = "tercero" });
        repositorio.Movimientos.Add(new MovimientoSaldo { Id = 2, Detalle = "segundo" });

        var movimientos = await servicio.ListarMovimientosAsync();

        Assert.Equal(["tercero", "segundo", "primero"], movimientos.Select(m => m.Detalle));
    }

    [Fact]
    public async Task Una_recarga_valida_suma_al_saldo_prepago_registra_el_movimiento_y_guarda_una_vez()
    {
        var cliente = NuevoCliente(saldoPrepago: 10m);
        var (servicio, repositorio) = Preparar(cliente);

        var movimiento = await servicio.RecargarAsync(new SolicitudRecarga(20m), Fecha);

        Assert.Equal(30m, cliente.SaldoPrepago);
        Assert.Equal(TipoMovimiento.Recarga, movimiento.Tipo);
        Assert.Equal(20m, movimiento.Monto);
        Assert.Equal(Fecha, movimiento.Fecha);
        Assert.Contains(movimiento, cliente.Movimientos);
        Assert.Equal(1, repositorio.VecesGuardado);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4.99)]
    [InlineData(500.01)]
    [InlineData(1000)]
    public async Task Una_recarga_fuera_del_rango_se_rechaza_y_no_se_guarda(double monto)
    {
        var cliente = NuevoCliente(saldoPrepago: 10m);
        var (servicio, repositorio) = Preparar(cliente);

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => servicio.RecargarAsync(new SolicitudRecarga((decimal)monto), Fecha));

        Assert.Contains("La recarga debe estar entre", error.Message);
        Assert.Equal(10m, cliente.SaldoPrepago);
        Assert.Empty(cliente.Movimientos);
        Assert.Equal(0, repositorio.VecesGuardado);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(500)]
    public async Task Las_recargas_en_los_limites_del_rango_se_aceptan(double monto)
    {
        var cliente = NuevoCliente();
        var (servicio, _) = Preparar(cliente);

        await servicio.RecargarAsync(new SolicitudRecarga((decimal)monto), Fecha);

        Assert.Equal((decimal)monto, cliente.SaldoPrepago);
    }

    [Fact]
    public async Task Canjear_una_tarjeta_valida_suma_su_monto_la_marca_canjeada_y_guarda_una_vez()
    {
        var cliente = NuevoCliente(saldoPrepago: 10m);
        var (servicio, repositorio) = Preparar(cliente);
        var tarjeta = NuevaTarjeta("TR-1234567890", 50m);
        repositorio.Tarjetas.Add(tarjeta);

        var movimiento = await servicio.CanjearTarjetaAsync(new SolicitudCanjeTarjeta("TR-1234567890"), Fecha);

        Assert.Equal(60m, cliente.SaldoPrepago);
        Assert.True(tarjeta.Canjeada);
        Assert.Equal(TipoMovimiento.RecargaTarjetaRegalo, movimiento.Tipo);
        Assert.Equal(50m, movimiento.Monto);
        Assert.Equal(Fecha, movimiento.Fecha);
        Assert.Equal(1, repositorio.VecesGuardado);
    }

    [Fact]
    public async Task El_codigo_de_la_tarjeta_se_normaliza_sin_espacios_y_en_mayusculas()
    {
        var cliente = NuevoCliente();
        var (servicio, repositorio) = Preparar(cliente);
        repositorio.Tarjetas.Add(NuevaTarjeta("TR-ABC123", 20m));

        await servicio.CanjearTarjetaAsync(new SolicitudCanjeTarjeta("  tr-abc123 "), Fecha);

        Assert.Equal(20m, cliente.SaldoPrepago);
    }

    [Theory]
    [InlineData("TR-0000000000")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Canjear_una_tarjeta_inexistente_se_rechaza_y_no_se_guarda(string? codigo)
    {
        var cliente = NuevoCliente(saldoPrepago: 10m);
        var (servicio, repositorio) = Preparar(cliente);

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => servicio.CanjearTarjetaAsync(new SolicitudCanjeTarjeta(codigo!), Fecha));

        Assert.Equal("No existe una tarjeta de regalo con ese código.", error.Message);
        Assert.Equal(10m, cliente.SaldoPrepago);
        Assert.Equal(0, repositorio.VecesGuardado);
    }

    [Fact]
    public async Task Canjear_una_tarjeta_ya_canjeada_se_rechaza_y_no_se_guarda()
    {
        var cliente = NuevoCliente(saldoPrepago: 10m);
        var (servicio, repositorio) = Preparar(cliente);
        repositorio.Tarjetas.Add(NuevaTarjeta("TR-1234567890", 50m, canjeada: true));

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => servicio.CanjearTarjetaAsync(new SolicitudCanjeTarjeta("TR-1234567890"), Fecha));

        Assert.Equal("La tarjeta de regalo TR-1234567890 ya fue canjeada.", error.Message);
        Assert.Equal(10m, cliente.SaldoPrepago);
        Assert.Empty(cliente.Movimientos);
        Assert.Equal(0, repositorio.VecesGuardado);
    }
}
