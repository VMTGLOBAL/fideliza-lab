using Deprati.Dominio;
using Deprati.Dominio.Contratos;

namespace Deprati.Pruebas;

public class ServicioTarjetasRegaloPruebas
{
    private static readonly DateTime Hoy = new(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    private static Cliente ClienteDemo() => new() { Id = 7, Nombre = "Johanna" };

    private static SolicitudTarjetaRegalo SolicitudValida() =>
        new("clasica", 20m, "María Pérez", "maria@correo.com", "¡Feliz cumpleaños!");

    private static (ServicioTarjetasRegalo Servicio, RepositorioTarjetasRegaloEnMemoria Repositorio) Armar()
    {
        var repositorio = new RepositorioTarjetasRegaloEnMemoria(ClienteDemo());
        return (new ServicioTarjetasRegalo(repositorio), repositorio);
    }

    [Fact]
    public async Task Emitir_una_tarjeta_valida_usa_el_cliente_el_codigo_y_la_fecha_recibidos_y_la_guarda()
    {
        var (servicio, repositorio) = Armar();

        var tarjeta = await servicio.EmitirAsync(SolicitudValida(), "TR-1234567890", Hoy);

        Assert.Same(tarjeta, Assert.Single(repositorio.Guardadas));
        Assert.Equal(7, tarjeta.ClienteId);
        Assert.Equal("TR-1234567890", tarjeta.Codigo);
        Assert.Equal(Hoy, tarjeta.Fecha);
        Assert.Equal("clasica", tarjeta.Estilo);
        Assert.Equal(20m, tarjeta.Monto);
        Assert.Equal("María Pérez", tarjeta.NombreDestinatario);
        Assert.Equal("maria@correo.com", tarjeta.CorreoDestinatario);
        Assert.Equal("¡Feliz cumpleaños!", tarjeta.Mensaje);
        Assert.False(tarjeta.Canjeada);
    }

    [Fact]
    public async Task Un_estilo_invalido_no_guarda_nada()
    {
        var (servicio, repositorio) = Armar();

        var error = await Assert.ThrowsAsync<ErrorDominio>(() =>
            servicio.EmitirAsync(SolicitudValida() with { Estilo = "inexistente" }, "TR-1", Hoy));

        Assert.Equal("Elige un estilo de tarjeta válido.", error.Message);
        Assert.Empty(repositorio.Guardadas);
    }

    [Fact]
    public async Task Un_monto_invalido_no_guarda_nada()
    {
        var (servicio, repositorio) = Armar();

        var error = await Assert.ThrowsAsync<ErrorDominio>(() =>
            servicio.EmitirAsync(SolicitudValida() with { Monto = 15m }, "TR-1", Hoy));

        Assert.Equal("El monto debe ser uno de: $10, $20, $30, $50, $100.", error.Message);
        Assert.Empty(repositorio.Guardadas);
    }

    [Fact]
    public async Task Un_correo_invalido_no_guarda_nada()
    {
        var (servicio, repositorio) = Armar();

        var error = await Assert.ThrowsAsync<ErrorDominio>(() =>
            servicio.EmitirAsync(SolicitudValida() with { CorreoDestinatario = "no-es-un-correo" }, "TR-1", Hoy));

        Assert.Equal("El correo de quien recibe la tarjeta no es válido.", error.Message);
        Assert.Empty(repositorio.Guardadas);
    }

    [Fact]
    public async Task El_listado_va_de_mayor_a_menor_id()
    {
        var (servicio, repositorio) = Armar();
        repositorio.Existentes.Add(new TarjetaRegalo { Id = 1, Codigo = "TR-A" });
        repositorio.Existentes.Add(new TarjetaRegalo { Id = 3, Codigo = "TR-C" });
        repositorio.Existentes.Add(new TarjetaRegalo { Id = 2, Codigo = "TR-B" });

        var tarjetas = await servicio.ListarAsync();

        Assert.Equal(["TR-C", "TR-B", "TR-A"], tarjetas.Select(t => t.Codigo));
    }
}
