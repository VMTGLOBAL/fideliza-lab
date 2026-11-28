namespace Deprati.Dominio;

public record Nivel(string Nombre, int PuntosMinimos, decimal PorcentajeSaldoGanado, string Beneficio);

/// <summary>
/// Programa de niveles de EJEMPLO. Deprati no publica un programa de puntos en su sitio;
/// estas reglas existen solo para reproducir la pantalla "Status" del modelo.
/// </summary>
public static class ProgramaNiveles
{
    public const decimal DolaresPorPunto = 10m;

    public static readonly Nivel[] Niveles =
    [
        new("Clásico", 0, 0.01m, "Ganas 1% de cada compra como saldo"),
        new("Plata", 20, 0.02m, "Ganas 2% de cada compra como saldo"),
        new("Oro", 40, 0.03m, "Ganas 3% de cada compra como saldo"),
    ];

    public static Nivel NivelDe(int puntos) => Niveles.Last(n => puntos >= n.PuntosMinimos);

    public static Nivel? Siguiente(int puntos) => Niveles.FirstOrDefault(n => n.PuntosMinimos > puntos);

    public static int PuntosParaSiguiente(int puntos) => Siguiente(puntos) is { } nivel ? nivel.PuntosMinimos - puntos : 0;

    /// <summary>Un punto por cada $10 completos de compra.</summary>
    public static int PuntosPorCompra(decimal total) => total <= 0 ? 0 : (int)Math.Floor(total / DolaresPorPunto);

    public static decimal SaldoGanadoPorCompra(int puntosActuales, decimal total) =>
        total <= 0 ? 0 : Math.Round(total * NivelDe(puntosActuales).PorcentajeSaldoGanado, 2, MidpointRounding.AwayFromZero);
}
