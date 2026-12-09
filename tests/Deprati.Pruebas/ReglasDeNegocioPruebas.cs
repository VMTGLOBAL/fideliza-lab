using Deprati.Dominio;
using Deprati.Dominio.Contratos;

namespace Deprati.Pruebas;

public class CalculadoraEnvioPruebas
{
    [Theory]
    [InlineData("Guayaquil", 3, 3.00, 0.00, 0.45, 3.45)]
    [InlineData("  QUITO ", 5, 3.00, 0.00, 0.45, 3.45)]
    [InlineData("Cuenca", 5, 5.00, 0.00, 0.75, 5.75)]
    [InlineData("Quito", 7.2, 3.00, 0.60, 0.54, 4.14)]
    public void Carga_liviana_cobra_base_hasta_5_kg_y_20_centavos_por_kilo_adicional(
        string ciudad, double peso, double tarifaBase, double adicional, double iva, double total)
    {
        var cotizacion = CalculadoraEnvio.Cotizar(ciudad, (decimal)peso, TipoCarga.Liviana);

        Assert.Equal(new CotizacionEnvio((decimal)tarifaBase, (decimal)adicional, (decimal)iva, (decimal)total), cotizacion);
    }

    [Theory]
    [InlineData("Guayaquil", 7, 3.50, 0.00)]
    [InlineData("Guayaquil", 16, 3.50, 4.50)]
    [InlineData("Manta", 16, 6.00, 4.50)]
    public void Carga_voluminosa_cobra_base_hasta_7_kg_y_50_centavos_por_kilo_adicional(
        string ciudad, double peso, double tarifaBase, double adicional)
    {
        var cotizacion = CalculadoraEnvio.Cotizar(ciudad, (decimal)peso, TipoCarga.Voluminosa, iva: 0);

        Assert.Equal((decimal)tarifaBase, cotizacion.Base);
        Assert.Equal((decimal)adicional, cotizacion.Adicional);
        Assert.Equal((decimal)(tarifaBase + adicional), cotizacion.Total);
    }

    [Fact]
    public void Galapagos_no_tiene_cobertura()
    {
        var error = Assert.Throws<ErrorDominio>(() => CalculadoraEnvio.Cotizar("Galápagos", 1, TipoCarga.Liviana));
        Assert.Contains("Galápagos", error.Message);
    }

    [Fact]
    public void Un_carrito_mixto_suma_una_tarifa_por_cada_tipo_de_carga()
    {
        var blusa = new Producto { Categoria = "Mujeres", PesoKg = 0.3m };
        var televisor = new Producto { Categoria = "Tecnología", Subcategoria = "TV y Video", PesoKg = 16m };

        var cotizacion = CalculadoraEnvio.Cotizar("Guayaquil", [(blusa, 2), (televisor, 1)], iva: 0);

        Assert.Equal(3.00m + 3.50m + 4.50m, cotizacion.Total);
    }

    [Theory]
    [InlineData("Mujeres", "Blusas y Camisas", true)]
    [InlineData("Tecnología", "Celulares", true)]
    [InlineData("Tecnología", "TV y Video", false)]
    [InlineData("Tecnología", "Audio", false)]
    [InlineData("Electrodomésticos", "Electromenores", false)]
    [InlineData("Colchones", "Colchones", false)]
    public void El_retiro_en_tienda_excluye_televisores_audio_linea_blanca_y_colchones(string categoria, string subcategoria, bool permite)
    {
        var producto = new Producto { Categoria = categoria, Subcategoria = subcategoria };

        Assert.Equal(permite, CalculadoraEnvio.PermiteRetiroEnTienda(producto));
    }
}

public class ProgramaNivelesPruebas
{
    [Theory]
    [InlineData(0, "Clásico", "Plata", 20)]
    [InlineData(19, "Clásico", "Plata", 1)]
    [InlineData(20, "Plata", "Oro", 20)]
    [InlineData(40, "Oro", null, 0)]
    [InlineData(95, "Oro", null, 0)]
    public void El_nivel_depende_de_los_puntos(int puntos, string nivel, string? siguiente, int faltan)
    {
        Assert.Equal(nivel, ProgramaNiveles.NivelDe(puntos).Nombre);
        Assert.Equal(siguiente, ProgramaNiveles.Siguiente(puntos)?.Nombre);
        Assert.Equal(faltan, ProgramaNiveles.PuntosParaSiguiente(puntos));
    }

    [Theory]
    [InlineData(9.99, 0)]
    [InlineData(10, 1)]
    [InlineData(59.99, 5)]
    public void Se_gana_un_punto_por_cada_10_dolares_completos(double total, int puntos) =>
        Assert.Equal(puntos, ProgramaNiveles.PuntosPorCompra((decimal)total));
}

public class ClientePruebas
{
    private static readonly DateTime Hoy = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    private static Cliente ClienteDemo() => new() { Id = 1, Nombre = "Johanna", SaldoPrepago = 25m, SaldoGanado = 4.28m, Puntos = 19 };

    [Fact]
    public void Recargar_suma_al_saldo_prepago_y_registra_el_movimiento()
    {
        var cliente = ClienteDemo();

        var movimiento = cliente.Recargar(20m, Hoy);

        Assert.Equal(45m, cliente.SaldoPrepago);
        Assert.Equal(TipoMovimiento.Recarga, movimiento.Tipo);
        Assert.Equal(20m, movimiento.Monto);
        Assert.Same(movimiento, Assert.Single(cliente.Movimientos));
    }

    [Theory]
    [InlineData(4.99)]
    [InlineData(500.01)]
    [InlineData(-10)]
    public void Recargar_rechaza_montos_fuera_del_rango(double monto)
    {
        var cliente = ClienteDemo();

        Assert.Throws<ErrorDominio>(() => cliente.Recargar((decimal)monto, Hoy));
        Assert.Equal(25m, cliente.SaldoPrepago);
    }

    [Fact]
    public void Pagar_consume_primero_el_saldo_ganado()
    {
        var cliente = ClienteDemo();

        cliente.Pagar(10m, "Pedido", Hoy);

        Assert.Equal(0m, cliente.SaldoGanado);
        Assert.Equal(19.28m, cliente.SaldoPrepago);
    }

    [Fact]
    public void Pagar_mas_que_el_saldo_total_falla_sin_tocar_el_saldo()
    {
        var cliente = ClienteDemo();

        Assert.Throws<ErrorDominio>(() => cliente.Pagar(29.29m, "Pedido", Hoy));
        Assert.Equal(29.28m, cliente.SaldoTotal);
    }

    [Fact]
    public void Una_tarjeta_de_regalo_se_canjea_una_sola_vez()
    {
        var cliente = ClienteDemo();
        var tarjeta = TarjetaRegalo.Emitir(1, "clasica", 50m, "Ana", "ana@example.com", "Feliz día", "TR-1", Hoy);

        cliente.RecargarConTarjeta(tarjeta, Hoy);

        Assert.Equal(75m, cliente.SaldoPrepago);
        Assert.Throws<ErrorDominio>(() => cliente.RecargarConTarjeta(tarjeta, Hoy));
        Assert.Equal(75m, cliente.SaldoPrepago);
    }

    [Theory]
    [InlineData("clasica", 15, "Ana", "ana@example.com")]
    [InlineData("inexistente", 20, "Ana", "ana@example.com")]
    [InlineData("clasica", 20, " ", "ana@example.com")]
    [InlineData("clasica", 20, "Ana", "no-es-correo")]
    public void Emitir_tarjeta_valida_estilo_monto_nombre_y_correo(string estilo, int monto, string nombre, string correo) =>
        Assert.Throws<ErrorDominio>(() => TarjetaRegalo.Emitir(1, estilo, monto, nombre, correo, null, "TR-1", Hoy));
}

public class CuponPruebas
{
    private static readonly DateTime Hoy = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

    private static Cupon Cupon(int pct = 15, decimal minimo = 50m, bool usado = false, int diasParaVencer = 30) => new()
    {
        Codigo = "MODA15", DescuentoPct = pct, MontoMinimo = minimo, Usado = usado, VenceEl = Hoy.AddDays(diasParaVencer),
    };

    [Fact]
    public void Aplica_el_porcentaje_sobre_el_subtotal() => Assert.Equal(9.00m, Cupon().Aplicar(59.99m, Hoy));

    [Fact]
    public void Rechaza_un_subtotal_menor_al_minimo() => Assert.Throws<ErrorDominio>(() => Cupon().Aplicar(49.99m, Hoy));

    [Fact]
    public void Rechaza_un_cupon_vencido() => Assert.Throws<ErrorDominio>(() => Cupon(diasParaVencer: -1).Aplicar(100m, Hoy));

    [Fact]
    public void Rechaza_un_cupon_usado() => Assert.Throws<ErrorDominio>(() => Cupon(usado: true).Aplicar(100m, Hoy));

    [Fact]
    public void Vence_al_terminar_el_dia_de_vencimiento()
    {
        var cupon = Cupon(diasParaVencer: 0);

        Assert.True(cupon.EstaVigente(Hoy.AddHours(5)));
        Assert.False(cupon.EstaVigente(Hoy.AddDays(1)));
    }
}

public class ServicioPedidosPruebas
{
    private static readonly DateTime Hoy = new(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Local Tienda = new() { Id = 7, Nombre = "Deprati Demo - Centro", Ciudad = "Guayaquil" };

    private static Cliente ClienteDemo() => new() { Id = 1, SaldoPrepago = 25m, SaldoGanado = 4.28m, Puntos = 19 };

    private static Producto Blusa() => new() { Sku = "17826458", Nombre = "Blusa", Categoria = "Mujeres", Precio = 19.99m, PesoKg = 0.3m };

    private static Producto Televisor() => new()
    {
        Sku = "DEMO-0701", Nombre = "Televisor", Categoria = "Tecnología", Subcategoria = "TV y Video", Precio = 479.99m, PesoKg = 16m,
    };

    private static DatosEntrega Retiro => new(Modalidad.RetiroEnTienda, Tienda, "", "");

    [Fact]
    public void Retiro_en_tienda_pagado_con_saldo_cobra_suma_puntos_y_sube_de_nivel()
    {
        var cliente = ClienteDemo();

        var pedido = ServicioPedidos.Crear(cliente, [new(Blusa(), 1, "M")], Retiro, MetodoPago.Saldo, null, Hoy);

        Assert.Equal(19.99m, pedido.Total);
        Assert.Equal(0m, pedido.CostoEnvio);
        Assert.Equal(7, pedido.LocalId);
        Assert.Equal(1, pedido.PuntosGanados);
        Assert.Equal(20, cliente.Puntos);
        Assert.Equal("Plata", ProgramaNiveles.NivelDe(cliente.Puntos).Nombre);
        Assert.Equal(9.29m, cliente.SaldoPrepago);
        // El 1% del nivel Clásico (el que tenía al comprar) vuelve como saldo ganado.
        Assert.Equal(0.20m, cliente.SaldoGanado);
        Assert.Equal("M", Assert.Single(pedido.Items).Talla);
    }

    [Fact]
    public void Domicilio_con_credito_suma_el_envio_y_no_descuenta_saldo()
    {
        var cliente = ClienteDemo();
        var entrega = new DatosEntrega(Modalidad.Domicilio, null, "Guayaquil", "Av. 9 de Octubre 100");

        var pedido = ServicioPedidos.Crear(cliente, [new(Blusa(), 1, "M")], entrega, MetodoPago.CreditoDeprati, null, Hoy);

        Assert.Equal(3.45m, pedido.CostoEnvio);
        Assert.Equal(23.44m, pedido.Total);
        Assert.Null(pedido.LocalId);
        Assert.Equal(25m, cliente.SaldoPrepago);
        Assert.Equal(2, pedido.PuntosGanados);
    }

    [Fact]
    public void El_cupon_descuenta_del_subtotal_y_queda_usado()
    {
        var cupon = new Cupon { Codigo = "BIENVENIDA10", DescuentoPct = 10, VenceEl = Hoy.AddDays(1) };

        var pedido = ServicioPedidos.Crear(ClienteDemo(), [new(Blusa(), 2, "M")], Retiro, MetodoPago.CreditoDeprati, cupon, Hoy);

        Assert.Equal(39.98m, pedido.Subtotal);
        Assert.Equal(4.00m, pedido.Descuento);
        Assert.Equal(35.98m, pedido.Total);
        Assert.True(cupon.Usado);
    }

    [Fact]
    public void Un_televisor_no_se_puede_retirar_en_tienda() =>
        Assert.Throws<ErrorDominio>(() =>
            ServicioPedidos.Crear(ClienteDemo(), [new(Televisor(), 1, "")], Retiro, MetodoPago.CreditoDeprati, null, Hoy));

    [Fact]
    public void Saldo_insuficiente_no_modifica_al_cliente_ni_al_cupon()
    {
        var cliente = ClienteDemo();
        var cupon = new Cupon { Codigo = "BIENVENIDA10", DescuentoPct = 10, VenceEl = Hoy.AddDays(1) };
        var entrega = new DatosEntrega(Modalidad.Domicilio, null, "Quito", "Av. Amazonas 100");

        Assert.Throws<ErrorDominio>(() =>
            ServicioPedidos.Crear(cliente, [new(Televisor(), 1, "")], entrega, MetodoPago.Saldo, cupon, Hoy));

        Assert.Equal(29.28m, cliente.SaldoTotal);
        Assert.Equal(19, cliente.Puntos);
        Assert.Empty(cliente.Movimientos);
        Assert.False(cupon.Usado);
    }

    [Fact]
    public void Rechaza_carrito_vacio_cantidad_invalida_y_producto_agotado()
    {
        var agotado = Blusa();
        agotado.Disponible = false;

        Assert.Throws<ErrorDominio>(() => ServicioPedidos.Crear(ClienteDemo(), [], Retiro, MetodoPago.CreditoDeprati, null, Hoy));
        Assert.Throws<ErrorDominio>(() => ServicioPedidos.Crear(ClienteDemo(), [new(Blusa(), 11, "M")], Retiro, MetodoPago.CreditoDeprati, null, Hoy));
        Assert.Throws<ErrorDominio>(() => ServicioPedidos.Crear(ClienteDemo(), [new(agotado, 1, "M")], Retiro, MetodoPago.CreditoDeprati, null, Hoy));
    }

    [Fact]
    public void Domicilio_exige_direccion_y_retiro_exige_tienda()
    {
        var sinDireccion = new DatosEntrega(Modalidad.Domicilio, null, "Quito", " ");
        var sinTienda = new DatosEntrega(Modalidad.RetiroEnTienda, null, "", "");

        Assert.Throws<ErrorDominio>(() => ServicioPedidos.Crear(ClienteDemo(), [new(Blusa(), 1, "M")], sinDireccion, MetodoPago.CreditoDeprati, null, Hoy));
        Assert.Throws<ErrorDominio>(() => ServicioPedidos.Crear(ClienteDemo(), [new(Blusa(), 1, "M")], sinTienda, MetodoPago.CreditoDeprati, null, Hoy));
    }

    [Fact]
    public async Task Crear_pedido_asincrono_carga_del_repositorio_cobra_y_guarda()
    {
        var cliente = ClienteDemo();
        var cupon = new Cupon { Codigo = "BIENVENIDA10", DescuentoPct = 10, VenceEl = Hoy.AddDays(1) };
        var repositorio = new RepositorioPedidosEnMemoria(cliente)
        {
            Productos = { Blusa() },
            Locales = { Tienda },
            Cupones = { cupon },
        };
        var solicitud = new SolicitudPedido(Modalidad.RetiroEnTienda, Tienda.Id, null, null, MetodoPago.Saldo,
            " bienvenida10 ", [new("17826458", 1, "M")]);

        var pedido = await new ServicioPedidos(repositorio).CrearAsync(solicitud, Hoy);

        Assert.Same(pedido, Assert.Single(repositorio.Guardados));
        Assert.Equal(Tienda.Id, pedido.LocalId);
        Assert.Equal("BIENVENIDA10", pedido.CodigoCupon);
        Assert.Equal(2.00m, pedido.Descuento);
        Assert.Equal(17.99m, pedido.Total);
        Assert.True(cupon.Usado);
        Assert.Equal(19 + pedido.PuntosGanados, cliente.Puntos);
        Assert.NotEmpty(cliente.Movimientos);
    }

    [Theory]
    [InlineData("NOEXISTE", 7, null, "No existe el producto NOEXISTE.")]
    [InlineData("17826458", 999, null, "La tienda elegida no existe.")]
    [InlineData("17826458", 7, " noexiste ", "No existe el cupón NOEXISTE.")]
    public async Task Crear_pedido_asincrono_rechaza_sku_tienda_o_cupon_inexistentes_y_no_guarda_nada(
        string sku, int localId, string? codigoCupon, string mensaje)
    {
        var cliente = ClienteDemo();
        var repositorio = new RepositorioPedidosEnMemoria(cliente) { Productos = { Blusa() }, Locales = { Tienda } };
        var solicitud = new SolicitudPedido(Modalidad.RetiroEnTienda, localId, null, null, MetodoPago.Saldo,
            codigoCupon, [new(sku, 1, "M")]);

        var error = await Assert.ThrowsAsync<ErrorDominio>(() => new ServicioPedidos(repositorio).CrearAsync(solicitud, Hoy));

        Assert.Equal(mensaje, error.Message);
        Assert.Empty(repositorio.Guardados);
        Assert.Equal(29.28m, cliente.SaldoTotal);
        Assert.Empty(cliente.Movimientos);
    }
}
