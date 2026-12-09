using Deprati.Dominio;
using Deprati.Dominio.Contratos;

namespace Deprati.Pruebas;

public class ServicioCotizacionPruebas
{
    private static readonly DateTime Hoy = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Local Tienda = new() { Id = 7, Nombre = "Deprati Demo - Centro", Ciudad = "Guayaquil" };

    private static Producto Blusa() => new() { Sku = "17826458", Nombre = "Blusa", Categoria = "Mujeres", Precio = 19.99m, PesoKg = 0.3m };

    private static Cupon CuponDeBienvenida() => new() { Codigo = "BIENVENIDA10", DescuentoPct = 10, VenceEl = Hoy.AddDays(1) };

    private static RepositorioCotizacionEnMemoria Repositorio() => new()
    {
        Productos = { Blusa() },
        Locales = { Tienda },
    };

    private static SolicitudPedido Retiro(string? cupon = null, int cantidad = 1, int? localId = 7) =>
        new(Modalidad.RetiroEnTienda, localId, null, null, MetodoPago.Saldo, cupon, [new("17826458", cantidad, "M")]);

    private static SolicitudPedido Domicilio(string ciudad, string direccion) =>
        new(Modalidad.Domicilio, null, ciudad, direccion, MetodoPago.CreditoDeprati, null, [new("17826458", 1, "M")]);

    private static Task<CotizacionPedido> Cotizar(RepositorioCotizacionEnMemoria repositorio, SolicitudPedido solicitud) =>
        new ServicioCotizacion(repositorio).CotizarAsync(solicitud, Hoy);

    [Fact]
    public async Task Retiro_en_tienda_cotiza_sin_costo_de_envio_y_con_tiempo_de_retiro()
    {
        var cotizacion = await Cotizar(Repositorio(), Retiro(cantidad: 2));

        Assert.Equal(new CotizacionPedido(39.98m, 0m, 0m, 39.98m, "Listo para retirar en 3 a 5 días laborables"), cotizacion);
    }

    [Fact]
    public async Task Domicilio_suma_el_envio_y_usa_el_tiempo_estimado_de_una_ciudad_principal()
    {
        var cotizacion = await Cotizar(Repositorio(), Domicilio(" Quito ", "Av. Amazonas 123"));

        Assert.Equal(19.99m, cotizacion.Subtotal);
        Assert.Equal(3.45m, cotizacion.CostoEnvio);
        Assert.Equal(23.44m, cotizacion.Total);
        Assert.Equal("5 a 7 días laborables", cotizacion.TiempoEstimado);
    }

    [Fact]
    public async Task Domicilio_a_una_ciudad_secundaria_cuesta_mas_y_tarda_mas_dias()
    {
        var cotizacion = await Cotizar(Repositorio(), Domicilio("Cuenca", "Calle Larga 1"));

        Assert.Equal(5.75m, cotizacion.CostoEnvio);
        Assert.Equal("7 a 10 días laborables", cotizacion.TiempoEstimado);
    }

    [Fact]
    public async Task El_cupon_se_normaliza_y_su_descuento_se_resta_del_total()
    {
        var repositorio = Repositorio();
        repositorio.Cupones.Add(CuponDeBienvenida());

        var cotizacion = await Cotizar(repositorio, Retiro(cupon: " bienvenida10 "));

        Assert.Equal(19.99m, cotizacion.Subtotal);
        Assert.Equal(2.00m, cotizacion.Descuento);
        Assert.Equal(17.99m, cotizacion.Total);
    }

    [Fact]
    public async Task Cotizar_no_marca_el_cupon_como_usado_ni_modifica_los_datos()
    {
        var repositorio = Repositorio();
        var cupon = CuponDeBienvenida();
        repositorio.Cupones.Add(cupon);

        await Cotizar(repositorio, Retiro(cupon: "BIENVENIDA10"));
        var segunda = await Cotizar(repositorio, Retiro(cupon: "BIENVENIDA10"));

        Assert.False(cupon.Usado);
        Assert.Equal(2.00m, segunda.Descuento);
        Assert.Single(repositorio.Productos);
        Assert.Single(repositorio.Locales);
        Assert.Single(repositorio.Cupones);
    }

    [Theory]
    [InlineData("NOEXISTE", 7, null, "No existe el producto NOEXISTE.")]
    [InlineData("17826458", 999, null, "La tienda elegida no existe.")]
    [InlineData("17826458", 7, " noexiste ", "No existe el cupón NOEXISTE.")]
    public async Task Rechaza_sku_tienda_o_cupon_inexistentes_con_su_mensaje(
        string sku, int localId, string? codigoCupon, string mensaje)
    {
        var solicitud = new SolicitudPedido(Modalidad.RetiroEnTienda, localId, null, null, MetodoPago.Saldo,
            codigoCupon, [new(sku, 1, "M")]);

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Cotizar(Repositorio(), solicitud));

        Assert.Equal(mensaje, error.Message);
    }

    [Fact]
    public async Task El_producto_inexistente_se_reporta_antes_que_la_tienda_o_el_cupon_inexistentes()
    {
        var solicitud = new SolicitudPedido(Modalidad.RetiroEnTienda, 999, null, null, MetodoPago.Saldo,
            "NOEXISTE", [new("NOEXISTE", 1, "M")]);

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Cotizar(Repositorio(), solicitud));

        Assert.Equal("No existe el producto NOEXISTE.", error.Message);
    }

    [Fact]
    public async Task Retiro_en_tienda_sin_tienda_elegida_pide_elegirla()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Cotizar(Repositorio(), Retiro(localId: null)));

        Assert.Equal("Elige la tienda donde retirarás tu pedido.", error.Message);
    }

    [Fact]
    public async Task Domicilio_sin_direccion_pide_indicarla()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Cotizar(Repositorio(), Domicilio("Quito", " ")));

        Assert.Equal("Indica la dirección de entrega.", error.Message);
    }

    [Fact]
    public async Task Un_cupon_vencido_rechaza_la_cotizacion()
    {
        var repositorio = Repositorio();
        repositorio.Cupones.Add(new Cupon { Codigo = "VIEJO", DescuentoPct = 10, VenceEl = Hoy.AddDays(-1) });

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Cotizar(repositorio, Retiro(cupon: "viejo")));

        Assert.Equal("El cupón VIEJO está vencido.", error.Message);
    }
}
