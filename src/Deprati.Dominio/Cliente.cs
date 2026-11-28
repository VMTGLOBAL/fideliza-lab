using System.Net.Mail;

namespace Deprati.Dominio;

public enum TipoMovimiento { Recarga, RecargaTarjetaRegalo, Compra, SaldoGanado }

public class MovimientoSaldo
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public DateTime Fecha { get; set; }
    public TipoMovimiento Tipo { get; set; }
    /// <summary>Positivo cuando entra saldo, negativo cuando sale.</summary>
    public decimal Monto { get; set; }
    public string Detalle { get; set; } = "";
}

public class Cliente
{
    public const decimal RecargaMinima = 5m;
    public const decimal RecargaMaxima = 500m;

    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string CodigoCliente { get; set; } = "";
    /// <summary>Saldo cargado por el cliente (recargas y tarjetas de regalo).</summary>
    public decimal SaldoPrepago { get; set; }
    /// <summary>Saldo que el cliente gana con sus compras según su nivel.</summary>
    public decimal SaldoGanado { get; set; }
    public int Puntos { get; set; }
    public List<MovimientoSaldo> Movimientos { get; set; } = [];

    public decimal SaldoTotal => SaldoPrepago + SaldoGanado;

    public MovimientoSaldo Recargar(decimal monto, DateTime fecha)
    {
        if (monto < RecargaMinima || monto > RecargaMaxima)
            throw new ErrorDominio($"La recarga debe estar entre {ErrorDominio.Dinero(RecargaMinima)} y {ErrorDominio.Dinero(RecargaMaxima)}.");
        SaldoPrepago += monto;
        return Registrar(TipoMovimiento.Recarga, monto, "Recarga de saldo", fecha);
    }

    public MovimientoSaldo RecargarConTarjeta(TarjetaRegalo tarjeta, DateTime fecha)
    {
        tarjeta.Canjear();
        SaldoPrepago += tarjeta.Monto;
        return Registrar(TipoMovimiento.RecargaTarjetaRegalo, tarjeta.Monto, $"Tarjeta de regalo {tarjeta.Codigo}", fecha);
    }

    /// <summary>Paga con saldo: primero consume el saldo ganado y luego el prepago.</summary>
    public MovimientoSaldo Pagar(decimal monto, string detalle, DateTime fecha)
    {
        if (monto <= 0) throw new ErrorDominio("El monto a pagar debe ser mayor que cero.");
        if (monto > SaldoTotal)
            throw new ErrorDominio($"Saldo insuficiente: tienes {ErrorDominio.Dinero(SaldoTotal)} y el total es {ErrorDominio.Dinero(monto)}.");
        var deGanado = Math.Min(SaldoGanado, monto);
        SaldoGanado -= deGanado;
        SaldoPrepago -= monto - deGanado;
        return Registrar(TipoMovimiento.Compra, -monto, detalle, fecha);
    }

    /// <summary>Suma los puntos y el saldo ganado de una compra. Devuelve los puntos sumados.</summary>
    public int RegistrarCompra(decimal total, string detalle, DateTime fecha)
    {
        var ganado = ProgramaNiveles.SaldoGanadoPorCompra(Puntos, total);
        var puntos = ProgramaNiveles.PuntosPorCompra(total);
        Puntos += puntos;
        if (ganado > 0)
        {
            SaldoGanado += ganado;
            Registrar(TipoMovimiento.SaldoGanado, ganado, detalle, fecha);
        }
        return puntos;
    }

    private MovimientoSaldo Registrar(TipoMovimiento tipo, decimal monto, string detalle, DateTime fecha)
    {
        var movimiento = new MovimientoSaldo { ClienteId = Id, Tipo = tipo, Monto = monto, Detalle = detalle, Fecha = fecha };
        Movimientos.Add(movimiento);
        return movimiento;
    }
}

public record EstiloRegalo(string Id, string Nombre, string Descripcion);

public class TarjetaRegalo
{
    /// <summary>Montos de ejemplo: el sitio de Deprati no publica los montos disponibles.</summary>
    public static readonly decimal[] MontosPermitidos = [10m, 20m, 30m, 50m, 100m];

    public static readonly EstiloRegalo[] Estilos =
    [
        new("clasica", "Clásica", "Roja y directa, para cualquier ocasión"),
        new("celebracion", "Celebración", "Para cumpleaños y logros"),
        new("navidad", "Navidad", "Para regalar en diciembre"),
    ];

    public int Id { get; set; }
    public int ClienteId { get; set; }
    public string Estilo { get; set; } = "";
    public decimal Monto { get; set; }
    public string NombreDestinatario { get; set; } = "";
    public string CorreoDestinatario { get; set; } = "";
    public string Mensaje { get; set; } = "";
    public string Codigo { get; set; } = "";
    public DateTime Fecha { get; set; }
    public bool Canjeada { get; set; }

    public static TarjetaRegalo Emitir(int clienteId, string estilo, decimal monto, string nombreDestinatario,
        string correoDestinatario, string? mensaje, string codigo, DateTime fecha)
    {
        if (!Estilos.Any(e => e.Id == estilo)) throw new ErrorDominio("Elige un estilo de tarjeta válido.");
        if (!MontosPermitidos.Contains(monto))
            throw new ErrorDominio($"El monto debe ser uno de: {string.Join(", ", MontosPermitidos.Select(m => $"${m:0}"))}.");
        if (string.IsNullOrWhiteSpace(nombreDestinatario)) throw new ErrorDominio("Indica el nombre de quien recibe la tarjeta.");
        if (!MailAddress.TryCreate(correoDestinatario?.Trim(), out _)) throw new ErrorDominio("El correo de quien recibe la tarjeta no es válido.");
        if (mensaje?.Length > 200) throw new ErrorDominio("El mensaje admite hasta 200 caracteres.");

        return new TarjetaRegalo
        {
            ClienteId = clienteId,
            Estilo = estilo,
            Monto = monto,
            NombreDestinatario = nombreDestinatario.Trim(),
            CorreoDestinatario = correoDestinatario!.Trim(),
            Mensaje = mensaje?.Trim() ?? "",
            Codigo = codigo,
            Fecha = fecha,
        };
    }

    public void Canjear()
    {
        if (Canjeada) throw new ErrorDominio($"La tarjeta de regalo {Codigo} ya fue canjeada.");
        Canjeada = true;
    }
}
