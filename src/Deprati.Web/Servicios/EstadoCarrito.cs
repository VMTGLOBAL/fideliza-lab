using Deprati.Dominio;

namespace Deprati.Web.Servicios;

public class ItemCarrito(Producto producto, string talla, int cantidad)
{
    public Producto Producto { get; } = producto;
    public string Talla { get; } = talla;
    public int Cantidad { get; set; } = cantidad;
    public decimal Importe => Producto.Precio * Cantidad;
}

/// <summary>Carrito en memoria del circuito de Blazor. Se pierde al recargar la página.</summary>
public class EstadoCarrito
{
    private readonly List<ItemCarrito> _items = [];

    public IReadOnlyList<ItemCarrito> Items => _items;
    public Modalidad Modalidad { get; set; } = Modalidad.RetiroEnTienda;
    public string CodigoCupon { get; set; } = "";
    public int Unidades => _items.Sum(i => i.Cantidad);
    public decimal Subtotal => _items.Sum(i => i.Importe);

    public event Action? AlCambiar;

    public void Agregar(Producto producto, string talla, int cantidad)
    {
        var existente = _items.FirstOrDefault(i => i.Producto.Sku == producto.Sku && i.Talla == talla);
        if (existente is null) _items.Add(new ItemCarrito(producto, talla, Limitar(cantidad)));
        else existente.Cantidad = Limitar(existente.Cantidad + cantidad);
        AlCambiar?.Invoke();
    }

    public void CambiarCantidad(ItemCarrito item, int cantidad)
    {
        if (cantidad < 1) _items.Remove(item);
        else item.Cantidad = Limitar(cantidad);
        AlCambiar?.Invoke();
    }

    public void Vaciar()
    {
        _items.Clear();
        CodigoCupon = "";
        AlCambiar?.Invoke();
    }

    private static int Limitar(int cantidad) => Math.Clamp(cantidad, 1, ServicioPedidos.CantidadMaximaPorLinea);
}
