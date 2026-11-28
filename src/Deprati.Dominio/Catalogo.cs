namespace Deprati.Dominio;

/// <summary>Error de regla de negocio. La API lo devuelve como 400 con el mensaje.</summary>
public class ErrorDominio(string mensaje) : Exception(mensaje)
{
    /// <summary>Dólares con punto decimal para los mensajes, sin depender de la configuración regional del servidor.</summary>
    internal static string Dinero(decimal valor) => "$" + valor.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
}

public class Categoria
{
    public string Id { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Slug { get; set; } = "";
    public string Url { get; set; } = "";
    public string? PadreId { get; set; }
    public string ImagenUrl { get; set; } = "";
}

public class Marca
{
    public string Slug { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Url { get; set; } = "";
}

public class Producto
{
    public string Sku { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Categoria { get; set; } = "";
    public string Subcategoria { get; set; } = "";
    public decimal Precio { get; set; }
    public decimal? PrecioAnterior { get; set; }
    public int DescuentoPct { get; set; }
    public string ImagenUrl { get; set; } = "";
    public string Url { get; set; } = "";
    public string Descripcion { get; set; } = "";
    /// <summary>Tallas separadas con "|".</summary>
    public string Tallas { get; set; } = "";
    /// <summary>Colores separados con "|".</summary>
    public string Colores { get; set; } = "";
    public bool Disponible { get; set; } = true;
    public decimal PesoKg { get; set; } = 0.5m;
    /// <summary>true cuando el producto es de ejemplo y no viene del sitio de Deprati.</summary>
    public bool EsDemo { get; set; }

    public bool TieneDescuento => PrecioAnterior is { } anterior && anterior > Precio;
    public string[] ListaTallas => Separar(Tallas);
    public string[] ListaColores => Separar(Colores);

    private static string[] Separar(string valor) =>
        valor.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

public class Local
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Ciudad { get; set; } = "";
    public string Direccion { get; set; } = "";
    public string Telefono { get; set; } = "";
    public TimeOnly Abre { get; set; }
    public TimeOnly Cierra { get; set; }
    public bool EsDemo { get; set; }

    public bool EstaAbierto(TimeOnly hora) => hora >= Abre && hora < Cierra;
}

public class Notificacion
{
    public int Id { get; set; }
    public string Titulo { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string ImagenUrl { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime Fecha { get; set; }
    public bool Nueva { get; set; } = true;
}

public class Cupon
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Titulo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public int DescuentoPct { get; set; }
    public decimal MontoMinimo { get; set; }
    public DateTime VenceEl { get; set; }
    public bool Usado { get; set; }

    public bool EstaVigente(DateTime fecha) => !Usado && fecha.Date <= VenceEl.Date;

    /// <summary>Devuelve el descuento en dólares para el subtotal, o lanza si el cupón no aplica.</summary>
    public decimal Aplicar(decimal subtotal, DateTime fecha)
    {
        if (Usado) throw new ErrorDominio($"El cupón {Codigo} ya fue usado.");
        if (fecha.Date > VenceEl.Date) throw new ErrorDominio($"El cupón {Codigo} está vencido.");
        if (subtotal < MontoMinimo)
            throw new ErrorDominio($"El cupón {Codigo} requiere una compra mínima de {ErrorDominio.Dinero(MontoMinimo)}.");
        return Math.Round(subtotal * DescuentoPct / 100m, 2, MidpointRounding.AwayFromZero);
    }
}
