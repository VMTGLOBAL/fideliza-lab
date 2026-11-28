using System.Globalization;
using System.Text;

namespace Deprati.Dominio;

public enum TipoCarga { Liviana, Voluminosa }

public record CotizacionEnvio(decimal Base, decimal Adicional, decimal Iva, decimal Total)
{
    public static readonly CotizacionEnvio Cero = new(0, 0, 0, 0);

    public static CotizacionEnvio operator +(CotizacionEnvio a, CotizacionEnvio b) =>
        new(a.Base + b.Base, a.Adicional + b.Adicional, a.Iva + b.Iva, a.Total + b.Total);
}

/// <summary>
/// Tarifas de entrega a domicilio publicadas en las preguntas frecuentes de deprati.com.ec
/// (extraídas el 2026-11-28).
/// </summary>
public static class CalculadoraEnvio
{
    /// <summary>IVA de Ecuador. El sitio solo dice "se agrega IVA"; el porcentaje es un supuesto configurable.</summary>
    public const decimal IvaPorDefecto = 0.15m;

    private static readonly string[] CategoriasVoluminosas = ["tecnologia", "electrodomesticos", "colchones"];
    private static readonly string[] SubcategoriasSinRetiro = ["tv y video", "audio"];

    public static bool EsCiudadPrincipal(string ciudad) => Normalizar(ciudad) is "guayaquil" or "quito";

    public static bool TieneCobertura(string ciudad) => !Normalizar(ciudad).Contains("galapagos");

    public static string TiempoEstimado(string ciudad) =>
        EsCiudadPrincipal(ciudad) ? "5 a 7 días laborables" : "7 a 10 días laborables";

    public static TipoCarga TipoDe(Producto producto) =>
        CategoriasVoluminosas.Contains(Normalizar(producto.Categoria)) ? TipoCarga.Voluminosa : TipoCarga.Liviana;

    /// <summary>El retiro en tienda no aplica para televisores, audio, línea blanca ni colchones.</summary>
    public static bool PermiteRetiroEnTienda(Producto producto) =>
        Normalizar(producto.Categoria) is not ("electrodomesticos" or "colchones")
        && !SubcategoriasSinRetiro.Contains(Normalizar(producto.Subcategoria));

    public static CotizacionEnvio Cotizar(string ciudad, decimal pesoKg, TipoCarga tipo, decimal iva = IvaPorDefecto)
    {
        if (string.IsNullOrWhiteSpace(ciudad)) throw new ErrorDominio("Indica la ciudad de entrega.");
        if (!TieneCobertura(ciudad)) throw new ErrorDominio("Galápagos no tiene cobertura de entrega a domicilio.");
        if (pesoKg <= 0) throw new ErrorDominio("El peso del envío debe ser mayor que cero.");

        var principal = EsCiudadPrincipal(ciudad);
        var (kilosBase, tarifaBase, porKiloAdicional) = tipo == TipoCarga.Liviana
            ? (5m, principal ? 3.00m : 5.00m, 0.20m)
            : (7m, principal ? 3.50m : 6.00m, 0.50m);

        var adicional = Math.Ceiling(Math.Max(0, pesoKg - kilosBase)) * porKiloAdicional;
        var impuesto = Math.Round((tarifaBase + adicional) * iva, 2, MidpointRounding.AwayFromZero);
        return new CotizacionEnvio(tarifaBase, adicional, impuesto, tarifaBase + adicional + impuesto);
    }

    /// <summary>Cotiza un carrito: agrupa el peso por tipo de carga y suma las tarifas de cada grupo.</summary>
    public static CotizacionEnvio Cotizar(string ciudad, IEnumerable<(Producto Producto, int Cantidad)> lineas, decimal iva = IvaPorDefecto) =>
        lineas.GroupBy(l => TipoDe(l.Producto))
            .Select(g => Cotizar(ciudad, g.Sum(l => l.Producto.PesoKg * l.Cantidad), g.Key, iva))
            .Aggregate(CotizacionEnvio.Cero, (suma, c) => suma + c);

    internal static string Normalizar(string texto)
    {
        var sinTildes = new StringBuilder();
        foreach (var c in (texto ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sinTildes.Append(c);
        return sinTildes.ToString();
    }
}
