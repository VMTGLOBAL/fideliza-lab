using System.Text.Json.Serialization;
using Deprati.Api;
using Deprati.Api.Datos;
using Deprati.Dominio;
using Deprati.Dominio.Contratos;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddDbContext<DepratiDbContext>(o => DepratiDbContext.Configurar(o, builder.Configuration));
builder.Services.AddModuloPedidos();
builder.Services.AddModuloCatalogo();
builder.Services.AddModuloNotificaciones();
builder.Services.AddModuloCliente();
builder.Services.AddModuloCupones();
builder.Services.AddModuloTarjetasRegalo();
builder.Services.AddModuloCotizacion();

var app = builder.Build();

using (var alcance = app.Services.CreateScope())
{
    var db = alcance.ServiceProvider.GetRequiredService<DepratiDbContext>();
    db.CrearEsquema();
    var carpetaDatos = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, app.Configuration["Semilla:Ruta"] ?? "../../data"));
    Sembrador.Sembrar(db, carpetaDatos);
}

app.MapGet("/", () => "API de la app Deprati. Los recursos están bajo /api.");

// Las reglas de negocio rotas llegan como ErrorDominio y se devuelven como 400 con su mensaje.
var api = app.MapGroup("/api").AddEndpointFilter(async (contexto, siguiente) =>
{
    try { return await siguiente(contexto); }
    catch (ErrorDominio error) { return Results.BadRequest(new RespuestaError(error.Message)); }
});

// ---------- Catálogo ----------

api.MapGet("/categorias", async (DepratiDbContext db) => await db.Categorias.AsNoTracking().OrderBy(c => c.Id).ToListAsync());

api.MapGet("/marcas", async (DepratiDbContext db) => await db.Marcas.AsNoTracking().OrderBy(m => m.Nombre).ToListAsync());

api.MapGet("/productos", async (string? categoria, string? marca, string? q, DepratiDbContext db) =>
{
    var consulta = db.Productos.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(categoria)) consulta = consulta.Where(p => p.Categoria == categoria);
    consulta = consulta.PorMarca(marca);
    if (!string.IsNullOrWhiteSpace(q))
    {
        var patron = $"%{q.Trim().ToLower()}%";
        consulta = consulta.Where(p => EF.Functions.Like(p.Nombre.ToLower(), patron) || EF.Functions.Like(p.Marca.ToLower(), patron));
    }
    // Primero los productos reales del sitio y después los de ejemplo.
    return await consulta.OrderBy(p => p.EsDemo).ThenBy(p => p.Nombre).ToListAsync();
});

api.MapGet("/productos/{sku}", async (string sku, DepratiDbContext db) =>
    await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Sku == sku) is { } producto
        ? Results.Ok(producto)
        : Results.NotFound(new RespuestaError($"No existe el producto {sku}.")));

api.MapGet("/locales", async (string? q, DepratiDbContext db) =>
{
    var consulta = db.Locales.AsNoTracking();
    if (!string.IsNullOrWhiteSpace(q))
    {
        var patron = $"%{q.Trim().ToLower()}%";
        consulta = consulta.Where(l => EF.Functions.Like(l.Nombre.ToLower(), patron) || EF.Functions.Like(l.Ciudad.ToLower(), patron));
    }
    return await consulta.OrderBy(l => l.Id).ToListAsync();
});

// ---------- Notificaciones ----------

api.MapGet("/notificaciones", async (DepratiDbContext db) => await db.Notificaciones.AsNoTracking().OrderBy(n => n.Id).ToListAsync());

api.MapPost("/notificaciones/marcar-leidas", async (DepratiDbContext db) =>
{
    await db.Notificaciones.Where(n => n.Nueva).ExecuteUpdateAsync(s => s.SetProperty(n => n.Nueva, false));
    return Results.NoContent();
});

api.MapDelete("/notificaciones/{id:int}", async (int id, DepratiDbContext db) =>
    await db.Notificaciones.Where(n => n.Id == id).ExecuteDeleteAsync() > 0
        ? Results.NoContent()
        : Results.NotFound(new RespuestaError($"No existe la notificación {id}.")));

// ---------- Cliente, saldo y niveles ----------

api.MapGet("/niveles", () => ProgramaNiveles.Niveles);

api.MapGet("/cliente", async (DepratiDbContext db) =>
{
    var cliente = await ClienteDemo(db);
    var nuevas = await db.Notificaciones.CountAsync(n => n.Nueva);
    return new ResumenCliente(cliente.Nombre, cliente.CodigoCliente, cliente.SaldoPrepago, cliente.SaldoGanado,
        cliente.SaldoTotal, cliente.Puntos, ProgramaNiveles.NivelDe(cliente.Puntos), ProgramaNiveles.Siguiente(cliente.Puntos),
        ProgramaNiveles.PuntosParaSiguiente(cliente.Puntos), nuevas);
});

api.MapGet("/cliente/movimientos", async (DepratiDbContext db) =>
    await db.Movimientos.AsNoTracking().OrderByDescending(m => m.Id).ToListAsync());

api.MapPost("/cliente/recargas", async (SolicitudRecarga solicitud, DepratiDbContext db) =>
{
    var cliente = await ClienteDemo(db);
    var movimiento = cliente.Recargar(solicitud.Monto, DateTime.UtcNow);
    await db.SaveChangesAsync();
    return movimiento;
});

api.MapPost("/cliente/recargas/tarjeta-regalo", async (SolicitudCanjeTarjeta solicitud, DepratiDbContext db) =>
{
    var codigo = solicitud.Codigo?.Trim().ToUpperInvariant() ?? "";
    var tarjeta = await db.TarjetasRegalo.FirstOrDefaultAsync(t => t.Codigo == codigo)
        ?? throw new ErrorDominio("No existe una tarjeta de regalo con ese código.");
    var cliente = await ClienteDemo(db);
    var movimiento = cliente.RecargarConTarjeta(tarjeta, DateTime.UtcNow);
    await db.SaveChangesAsync();
    return movimiento;
});

// ---------- Cupones ----------

api.MapGet("/cupones", async (DepratiDbContext db) => await db.Cupones.AsNoTracking().OrderBy(c => c.Id).ToListAsync());

// ---------- Tarjetas de regalo ----------

api.MapGet("/tarjetas-regalo/opciones", () => new OpcionesTarjetaRegalo(TarjetaRegalo.Estilos, TarjetaRegalo.MontosPermitidos));

api.MapGet("/tarjetas-regalo", async (DepratiDbContext db) =>
    await db.TarjetasRegalo.AsNoTracking().OrderByDescending(t => t.Id).ToListAsync());

api.MapPost("/tarjetas-regalo", async (SolicitudTarjetaRegalo solicitud, DepratiDbContext db) =>
{
    var cliente = await ClienteDemo(db);
    var codigo = $"TR-{Random.Shared.NextInt64(1_000_000_000, 10_000_000_000)}";
    var tarjeta = TarjetaRegalo.Emitir(cliente.Id, solicitud.Estilo, solicitud.Monto, solicitud.NombreDestinatario,
        solicitud.CorreoDestinatario, solicitud.Mensaje, codigo, DateTime.UtcNow);
    db.TarjetasRegalo.Add(tarjeta);
    await db.SaveChangesAsync();
    return tarjeta;
});

// ---------- Pedidos ----------

api.MapGet("/pedidos", async (DepratiDbContext db) =>
    await db.Pedidos.AsNoTracking().Include(p => p.Items).OrderByDescending(p => p.Id).ToListAsync());

api.MapPost("/pedidos/cotizar", async (SolicitudPedido solicitud, DepratiDbContext db) =>
{
    var (lineas, entrega, cupon) = await CargarPedido(solicitud, db);
    var subtotal = lineas.Sum(l => l.Producto.Precio * l.Cantidad);
    var descuento = cupon?.Aplicar(subtotal, DateTime.UtcNow) ?? 0m;
    var (costoEnvio, _, ciudad) = ServicioPedidos.ResolverEntrega(lineas, entrega);
    var tiempo = entrega.Modalidad == Modalidad.Domicilio
        ? CalculadoraEnvio.TiempoEstimado(ciudad)
        : "Listo para retirar en 3 a 5 días laborables";
    return new CotizacionPedido(subtotal, descuento, costoEnvio, subtotal - descuento + costoEnvio, tiempo);
});

api.MapPost("/pedidos", (SolicitudPedido solicitud, ServicioPedidos servicio) =>
    servicio.CrearAsync(solicitud, DateTime.UtcNow));

app.Run();

// La app no tiene inicio de sesión: siempre opera con el cliente de ejemplo sembrado.
static Task<Cliente> ClienteDemo(DepratiDbContext db) => db.Clientes.OrderBy(c => c.Id).FirstAsync();

static async Task<(List<LineaCarrito> Lineas, DatosEntrega Entrega, Cupon? Cupon)> CargarPedido(SolicitudPedido solicitud, DepratiDbContext db)
{
    var lineas = new List<LineaCarrito>();
    foreach (var linea in solicitud.Lineas ?? [])
    {
        var producto = await db.Productos.AsNoTracking().FirstOrDefaultAsync(p => p.Sku == linea.Sku)
            ?? throw new ErrorDominio($"No existe el producto {linea.Sku}.");
        lineas.Add(new LineaCarrito(producto, linea.Cantidad, linea.Talla ?? ""));
    }

    Local? local = null;
    if (solicitud.Modalidad == Modalidad.RetiroEnTienda && solicitud.LocalId is { } localId)
        local = await db.Locales.FirstOrDefaultAsync(l => l.Id == localId)
            ?? throw new ErrorDominio("La tienda elegida no existe.");

    Cupon? cupon = null;
    if (!string.IsNullOrWhiteSpace(solicitud.CodigoCupon))
    {
        var codigo = solicitud.CodigoCupon.Trim().ToUpperInvariant();
        cupon = await db.Cupones.FirstOrDefaultAsync(c => c.Codigo == codigo)
            ?? throw new ErrorDominio($"No existe el cupón {codigo}.");
    }

    return (lineas, new DatosEntrega(solicitud.Modalidad, local, solicitud.Ciudad ?? "", solicitud.Direccion ?? ""), cupon);
}
