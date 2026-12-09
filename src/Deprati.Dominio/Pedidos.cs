using Deprati.Dominio.Contratos;

namespace Deprati.Dominio;

public enum Modalidad { RetiroEnTienda, Domicilio }

public enum MetodoPago { Saldo, CreditoDeprati }

public class PedidoItem
{
    public int Id { get; set; }
    public int PedidoId { get; set; }
    public string Sku { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Talla { get; set; } = "";
    public decimal Precio { get; set; }
    public int Cantidad { get; set; }

    public decimal Importe => Precio * Cantidad;
}

public class Pedido
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string Numero { get; set; } = "";
    public DateTime Fecha { get; set; }
    public Modalidad Modalidad { get; set; }
    public MetodoPago MetodoPago { get; set; }
    public int? LocalId { get; set; }
    /// <summary>Nombre de la tienda de retiro o dirección de entrega, listo para mostrar.</summary>
    public string Destino { get; set; } = "";
    public string Ciudad { get; set; } = "";
    public string CodigoCupon { get; set; } = "";
    public decimal Subtotal { get; set; }
    public decimal Descuento { get; set; }
    public decimal CostoEnvio { get; set; }
    public decimal Total { get; set; }
    public int PuntosGanados { get; set; }
    public List<PedidoItem> Items { get; set; } = [];
}

public record LineaCarrito(Producto Producto, int Cantidad, string Talla);

public record DatosEntrega(Modalidad Modalidad, Local? Local, string Ciudad, string Direccion);

/// <summary>
/// Caso de uso «crear pedido». <see cref="CrearAsync"/> pide sus datos al puerto <see cref="IRepositorioPedidos"/>;
/// <see cref="Crear"/> y <see cref="ResolverEntrega"/> son reglas puras, sin persistencia.
/// </summary>
public class ServicioPedidos(IRepositorioPedidos repositorio)
{
    public const int CantidadMaximaPorLinea = 10;

    /// <summary>Carga productos, tienda, cupón y cliente desde el repositorio, arma el pedido y lo guarda.</summary>
    public async Task<Pedido> CrearAsync(SolicitudPedido solicitud, DateTime fecha)
    {
        var lineas = await CargarLineasAsync(solicitud);
        var local = await CargarLocalAsync(solicitud);
        var cupon = await CargarCuponAsync(solicitud);
        var entrega = new DatosEntrega(solicitud.Modalidad, local, solicitud.Ciudad ?? "", solicitud.Direccion ?? "");
        var cliente = await repositorio.ObtenerClienteDemoAsync();

        var pedido = Crear(cliente, lineas, entrega, solicitud.MetodoPago, cupon, fecha);
        await repositorio.GuardarAsync(pedido);
        return pedido;
    }

    private async Task<List<LineaCarrito>> CargarLineasAsync(SolicitudPedido solicitud)
    {
        var lineas = new List<LineaCarrito>();
        foreach (var linea in solicitud.Lineas ?? [])
        {
            var producto = await repositorio.BuscarProductoAsync(linea.Sku)
                ?? throw new ErrorDominio($"No existe el producto {linea.Sku}.");
            lineas.Add(new LineaCarrito(producto, linea.Cantidad, linea.Talla ?? ""));
        }
        return lineas;
    }

    private async Task<Local?> CargarLocalAsync(SolicitudPedido solicitud)
    {
        if (solicitud.Modalidad != Modalidad.RetiroEnTienda || solicitud.LocalId is not { } localId) return null;
        return await repositorio.BuscarLocalAsync(localId) ?? throw new ErrorDominio("La tienda elegida no existe.");
    }

    private async Task<Cupon?> CargarCuponAsync(SolicitudPedido solicitud)
    {
        if (string.IsNullOrWhiteSpace(solicitud.CodigoCupon)) return null;
        var codigo = solicitud.CodigoCupon.Trim().ToUpperInvariant();
        return await repositorio.BuscarCuponAsync(codigo) ?? throw new ErrorDominio($"No existe el cupón {codigo}.");
    }

    /// <summary>
    /// Arma el pedido, cobra al cliente si paga con saldo, suma sus puntos y marca el cupón como usado.
    /// Valida todo antes de modificar al cliente o al cupón.
    /// </summary>
    public static Pedido Crear(Cliente cliente, IReadOnlyList<LineaCarrito> lineas, DatosEntrega entrega,
        MetodoPago metodoPago, Cupon? cupon, DateTime fecha)
    {
        if (lineas.Count == 0) throw new ErrorDominio("El carrito está vacío.");
        foreach (var linea in lineas)
        {
            if (linea.Cantidad < 1 || linea.Cantidad > CantidadMaximaPorLinea)
                throw new ErrorDominio($"La cantidad de \"{linea.Producto.Nombre}\" debe estar entre 1 y {CantidadMaximaPorLinea}.");
            if (!linea.Producto.Disponible)
                throw new ErrorDominio($"\"{linea.Producto.Nombre}\" no está disponible.");
        }

        var subtotal = lineas.Sum(l => l.Producto.Precio * l.Cantidad);
        var descuento = cupon?.Aplicar(subtotal, fecha) ?? 0m;
        var (costoEnvio, destino, ciudad) = ResolverEntrega(lineas, entrega);
        var total = subtotal - descuento + costoEnvio;
        if (metodoPago == MetodoPago.Saldo && total > cliente.SaldoTotal)
            throw new ErrorDominio($"Saldo insuficiente: tienes {ErrorDominio.Dinero(cliente.SaldoTotal)} y el total es {ErrorDominio.Dinero(total)}.");

        var numero = $"DP-{fecha:yyyyMMddHHmmss}";
        if (metodoPago == MetodoPago.Saldo) cliente.Pagar(total, $"Pedido {numero}", fecha);
        var puntos = cliente.RegistrarCompra(total, $"Saldo ganado por el pedido {numero}", fecha);
        if (cupon is not null) cupon.Usado = true;

        return new Pedido
        {
            ClienteId = cliente.Id,
            Numero = numero,
            Fecha = fecha,
            Modalidad = entrega.Modalidad,
            MetodoPago = metodoPago,
            LocalId = entrega.Modalidad == Modalidad.RetiroEnTienda ? entrega.Local!.Id : null,
            Destino = destino,
            Ciudad = ciudad,
            CodigoCupon = cupon?.Codigo ?? "",
            Subtotal = subtotal,
            Descuento = descuento,
            CostoEnvio = costoEnvio,
            Total = total,
            PuntosGanados = puntos,
            Items = lineas.Select(l => new PedidoItem
            {
                Sku = l.Producto.Sku,
                Nombre = l.Producto.Nombre,
                Talla = l.Talla,
                Precio = l.Producto.Precio,
                Cantidad = l.Cantidad,
            }).ToList(),
        };
    }

    public static (decimal Costo, string Destino, string Ciudad) ResolverEntrega(IReadOnlyList<LineaCarrito> lineas, DatosEntrega entrega)
    {
        if (entrega.Modalidad == Modalidad.RetiroEnTienda)
        {
            if (entrega.Local is null) throw new ErrorDominio("Elige la tienda donde retirarás tu pedido.");
            var sinRetiro = lineas.FirstOrDefault(l => !CalculadoraEnvio.PermiteRetiroEnTienda(l.Producto));
            if (sinRetiro is not null)
                throw new ErrorDominio($"\"{sinRetiro.Producto.Nombre}\" no aplica para retiro en tienda; elige entrega a domicilio.");
            return (0m, entrega.Local.Nombre, entrega.Local.Ciudad);
        }

        if (string.IsNullOrWhiteSpace(entrega.Direccion)) throw new ErrorDominio("Indica la dirección de entrega.");
        var cotizacion = CalculadoraEnvio.Cotizar(entrega.Ciudad, lineas.Select(l => (l.Producto, l.Cantidad)));
        return (cotizacion.Total, entrega.Direccion.Trim(), entrega.Ciudad.Trim());
    }
}
