using System.Globalization;
using System.Text.Json.Nodes;
using Deprati.Dominio;

namespace Deprati.Api.Datos;

/// <summary>Carga los datos semilla de la carpeta data/ la primera vez que se crea la base.</summary>
public static class Sembrador
{
    // Fecha en que se extrajeron las promociones del sitio.
    private static readonly DateTime FechaExtraccion = new(2026, 11, 28, 19, 47, 0, DateTimeKind.Utc);

    public static void Sembrar(DepratiDbContext db, string carpeta)
    {
        if (db.Clientes.Any()) return;
        if (!Directory.Exists(carpeta))
            throw new DirectoryNotFoundException($"No existe la carpeta de datos semilla: {carpeta}");

        db.Categorias.AddRange(LeerJson(carpeta, "categorias.json").Select(n => new Categoria
        {
            Id = Texto(n, "id"),
            Nombre = Texto(n, "nombre"),
            Slug = Texto(n, "slug"),
            Url = Texto(n, "url"),
            PadreId = n["padre_id"]?.GetValue<string>(),
            ImagenUrl = Texto(n, "imagen_url"),
        }));

        db.Marcas.AddRange(LeerJson(carpeta, "marcas.json").Select(n => new Marca
        {
            Slug = Texto(n, "slug"),
            Nombre = Texto(n, "nombre"),
            Url = Texto(n, "url"),
        }));

        db.Notificaciones.AddRange(LeerJson(carpeta, "promociones.json").Select(n => new Notificacion
        {
            Titulo = Texto(n, "titulo"),
            Tipo = Texto(n, "tipo"),
            ImagenUrl = Texto(n, "imagen_url"),
            Url = Texto(n, "url"),
            Fecha = FechaExtraccion,
        }));

        db.Locales.AddRange(LeerJson(carpeta, "locales.json").Select(n => new Local
        {
            Nombre = Texto(n, "nombre"),
            Ciudad = Texto(n, "ciudad"),
            Direccion = Texto(n, "direccion"),
            Telefono = Texto(n, "telefono"),
            Abre = TimeOnly.Parse(Texto(n, "abre"), CultureInfo.InvariantCulture),
            Cierra = TimeOnly.Parse(Texto(n, "cierra"), CultureInfo.InvariantCulture),
            EsDemo = n["es_demo"]?.GetValue<bool>() ?? false,
        }));

        db.Cupones.AddRange(LeerJson(carpeta, "cupones.json").Select(n => new Cupon
        {
            Codigo = Texto(n, "codigo"),
            Titulo = Texto(n, "titulo"),
            Descripcion = Texto(n, "descripcion"),
            DescuentoPct = n["descuento_pct"]!.GetValue<int>(),
            MontoMinimo = n["monto_minimo"]!.GetValue<decimal>(),
            VenceEl = DateTime.SpecifyKind(DateTime.Parse(Texto(n, "vence_el"), CultureInfo.InvariantCulture), DateTimeKind.Utc),
        }));

        db.Productos.AddRange(LectorCsv.Leer(File.ReadAllText(Path.Combine(carpeta, "productos.csv"))).Select(f => new Producto
        {
            Sku = f["sku"],
            Nombre = f["nombre"],
            Marca = f["marca"],
            Categoria = f["categoria"],
            Subcategoria = f["subcategoria"],
            Precio = Decimal(f["precio"]) ?? throw new FormatException($"El producto {f["sku"]} no tiene precio."),
            PrecioAnterior = Decimal(f["precio_anterior"]),
            DescuentoPct = (int)(Decimal(f["descuento_pct"]) ?? 0),
            ImagenUrl = f["imagen_url"],
            Url = f["url"],
            Descripcion = f["descripcion_corta"],
            Tallas = f["tallas_disponibles"],
            Colores = f["colores_disponibles"],
            Disponible = f["disponible"] != "false",
            PesoKg = Decimal(f["peso_kg"]) ?? 0.5m,
            EsDemo = f["es_demo"] == "true",
        }));

        var cliente = JsonNode.Parse(File.ReadAllText(Path.Combine(carpeta, "cliente.json")))!;
        db.Clientes.Add(new Cliente
        {
            Nombre = Texto(cliente, "nombre"),
            CodigoCliente = Texto(cliente, "codigo_cliente"),
            SaldoPrepago = cliente["saldo_prepago"]!.GetValue<decimal>(),
            SaldoGanado = cliente["saldo_ganado"]!.GetValue<decimal>(),
            Puntos = cliente["puntos"]!.GetValue<int>(),
        });

        db.SaveChanges();
    }

    private static IEnumerable<JsonNode> LeerJson(string carpeta, string archivo) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(carpeta, archivo)))!.AsArray().Select(n => n!);

    private static string Texto(JsonNode nodo, string clave) => nodo[clave]?.GetValue<string>() ?? "";

    private static decimal? Decimal(string valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : decimal.Parse(valor, CultureInfo.InvariantCulture);
}
