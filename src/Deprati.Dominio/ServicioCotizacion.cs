using Deprati.Dominio.Contratos;

namespace Deprati.Dominio;

/// <summary>
/// Caso de uso «cotizar pedido»: calcula los totales antes de confirmar la compra. Pide sus datos al puerto
/// <see cref="IRepositorioCotizacion"/> y no modifica nada: el cupón no se marca como usado ni se toca al cliente.
/// </summary>
public class ServicioCotizacion(IRepositorioCotizacion repositorio)
{
    private const string TiempoRetiroEnTienda = "Listo para retirar en 3 a 5 días laborables";

    /// <summary>Carga productos, tienda y cupón desde el repositorio y calcula subtotal, descuento, envío y total.</summary>
    public async Task<CotizacionPedido> CotizarAsync(SolicitudPedido solicitud, DateTime fecha)
    {
        var lineas = await CargarLineasAsync(solicitud);
        var local = await CargarLocalAsync(solicitud);
        var cupon = await CargarCuponAsync(solicitud);
        var entrega = new DatosEntrega(solicitud.Modalidad, local, solicitud.Ciudad ?? "", solicitud.Direccion ?? "");

        var subtotal = lineas.Sum(l => l.Producto.Precio * l.Cantidad);
        var descuento = cupon?.Aplicar(subtotal, fecha) ?? 0m;
        var (costoEnvio, _, ciudad) = ServicioPedidos.ResolverEntrega(lineas, entrega);
        return new CotizacionPedido(subtotal, descuento, costoEnvio, subtotal - descuento + costoEnvio,
            TiempoEstimado(entrega.Modalidad, ciudad));
    }

    private static string TiempoEstimado(Modalidad modalidad, string ciudad) =>
        modalidad == Modalidad.Domicilio ? CalculadoraEnvio.TiempoEstimado(ciudad) : TiempoRetiroEnTienda;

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
}
