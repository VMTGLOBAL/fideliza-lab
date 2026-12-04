using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Deprati.Dominio;
using Deprati.Dominio.Contratos;

namespace Deprati.Web.Servicios;

/// <summary>Error que la interfaz puede mostrar tal cual al usuario.</summary>
public class ErrorApi(string mensaje) : Exception(mensaje);

/// <summary>Cliente HTTP tipado de la API de Deprati.</summary>
public class ApiCliente(HttpClient http)
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<ResumenCliente> Cliente() => Get<ResumenCliente>("api/cliente");
    public Task<List<MovimientoSaldo>> Movimientos() => Get<List<MovimientoSaldo>>("api/cliente/movimientos");
    public Task<Nivel[]> Niveles() => Get<Nivel[]>("api/niveles");
    public Task<List<Categoria>> Categorias() => Get<List<Categoria>>("api/categorias");
    public Task<List<Producto>> Productos(string? marca = null) =>
        Get<List<Producto>>(string.IsNullOrWhiteSpace(marca) ? "api/productos" : $"api/productos?marca={Uri.EscapeDataString(marca)}");
    public Task<Producto> Producto(string sku) => Get<Producto>($"api/productos/{Uri.EscapeDataString(sku)}");
    public Task<List<Local>> Locales() => Get<List<Local>>("api/locales");
    public Task<List<Notificacion>> Notificaciones() => Get<List<Notificacion>>("api/notificaciones");
    public Task<List<Cupon>> Cupones() => Get<List<Cupon>>("api/cupones");
    public Task<OpcionesTarjetaRegalo> OpcionesTarjetaRegalo() => Get<OpcionesTarjetaRegalo>("api/tarjetas-regalo/opciones");
    public Task<List<Pedido>> Pedidos() => Get<List<Pedido>>("api/pedidos");

    public Task MarcarNotificacionesLeidas() => Enviar(HttpMethod.Post, "api/notificaciones/marcar-leidas");
    public Task EliminarNotificacion(int id) => Enviar(HttpMethod.Delete, $"api/notificaciones/{id}");

    public Task<MovimientoSaldo> Recargar(decimal monto) =>
        Post<MovimientoSaldo>("api/cliente/recargas", new SolicitudRecarga(monto));

    public Task<MovimientoSaldo> RecargarConTarjeta(string codigo) =>
        Post<MovimientoSaldo>("api/cliente/recargas/tarjeta-regalo", new SolicitudCanjeTarjeta(codigo));

    public Task<TarjetaRegalo> ComprarTarjetaRegalo(SolicitudTarjetaRegalo solicitud) =>
        Post<TarjetaRegalo>("api/tarjetas-regalo", solicitud);

    public Task<CotizacionPedido> CotizarPedido(SolicitudPedido solicitud) =>
        Post<CotizacionPedido>("api/pedidos/cotizar", solicitud);

    public Task<Pedido> CrearPedido(SolicitudPedido solicitud) => Post<Pedido>("api/pedidos", solicitud);

    private async Task<T> Get<T>(string ruta)
    {
        using var respuesta = await Ejecutar(() => http.GetAsync(ruta));
        return await Leer<T>(respuesta);
    }

    private async Task<T> Post<T>(string ruta, object cuerpo)
    {
        using var respuesta = await Ejecutar(() => http.PostAsJsonAsync(ruta, cuerpo, Opciones));
        return await Leer<T>(respuesta);
    }

    private async Task Enviar(HttpMethod metodo, string ruta)
    {
        using var respuesta = await Ejecutar(() => http.SendAsync(new HttpRequestMessage(metodo, ruta)));
    }

    private async Task<HttpResponseMessage> Ejecutar(Func<Task<HttpResponseMessage>> llamada)
    {
        HttpResponseMessage respuesta;
        try
        {
            respuesta = await llamada();
        }
        catch (HttpRequestException)
        {
            throw new ErrorApi($"No se pudo conectar con la API en {http.BaseAddress}. Verifica que esté en ejecución.");
        }

        if (respuesta.IsSuccessStatusCode) return respuesta;

        string? mensaje = null;
        try { mensaje = (await respuesta.Content.ReadFromJsonAsync<RespuestaError>(Opciones))?.Mensaje; }
        catch (JsonException) { /* La respuesta de error no trae el formato esperado; se usa el mensaje genérico. */ }
        var codigo = (int)respuesta.StatusCode;
        respuesta.Dispose();
        throw new ErrorApi(mensaje ?? $"La API respondió con el código {codigo}.");
    }

    private static async Task<T> Leer<T>(HttpResponseMessage respuesta) =>
        await respuesta.Content.ReadFromJsonAsync<T>(Opciones) ?? throw new ErrorApi("La API devolvió una respuesta vacía.");
}

public static class Formato
{
    private static readonly CultureInfo Ecuador = CultureInfo.GetCultureInfo("es-EC");

    /// <summary>Dólares con punto decimal, como los muestra deprati.com.ec.</summary>
    public static string Dinero(decimal valor) =>
        (valor < 0 ? "-$" : "$") + Math.Abs(valor).ToString("#,##0.00", CultureInfo.InvariantCulture);

    /// <summary>Las fechas se guardan en UTC y se muestran en la hora local del servidor.</summary>
    public static string Fecha(DateTime fechaUtc) =>
        DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc).ToLocalTime().ToString("dd-MMM-yyyy", Ecuador).ToUpperInvariant().Replace(".", "");

    public static string FechaHora(DateTime fechaUtc) =>
        DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc).ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>Número para atributos SVG: siempre con punto decimal.</summary>
    public static string Svg(double valor) => valor.ToString("0.##", CultureInfo.InvariantCulture);
}
