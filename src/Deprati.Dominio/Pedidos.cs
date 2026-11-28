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

public static class ServicioPedidos
{
    public const int CantidadMaximaPorLinea = 10;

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
