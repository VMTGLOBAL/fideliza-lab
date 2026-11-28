namespace Deprati.Dominio.Contratos;

// Mensajes que intercambian la API y el frontend.

public record RespuestaError(string Mensaje);

public record ResumenCliente(
    string Nombre,
    string CodigoCliente,
    decimal SaldoPrepago,
    decimal SaldoGanado,
    decimal SaldoTotal,
    int Puntos,
    Nivel NivelActual,
    Nivel? NivelSiguiente,
    int PuntosParaSiguiente,
    int NotificacionesNuevas);

public record SolicitudRecarga(decimal Monto);

public record SolicitudCanjeTarjeta(string Codigo);

public record SolicitudTarjetaRegalo(string Estilo, decimal Monto, string NombreDestinatario, string CorreoDestinatario, string? Mensaje);

public record OpcionesTarjetaRegalo(EstiloRegalo[] Estilos, decimal[] Montos);

public record LineaPedido(string Sku, int Cantidad, string Talla);

public record SolicitudPedido(
    Modalidad Modalidad,
    int? LocalId,
    string? Ciudad,
    string? Direccion,
    MetodoPago MetodoPago,
    string? CodigoCupon,
    List<LineaPedido> Lineas);

/// <summary>Totales de un pedido antes de confirmarlo.</summary>
public record CotizacionPedido(decimal Subtotal, decimal Descuento, decimal CostoEnvio, decimal Total, string TiempoEstimado);
