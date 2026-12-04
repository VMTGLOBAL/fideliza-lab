using System.Globalization;
using Deprati.Dominio;

namespace Deprati.Pruebas;

public class CodigoBarrasItfPruebas
{
    [Fact]
    public void Codifica_un_par_de_digitos_entre_el_inicio_y_el_fin()
    {
        var barras = CodigoBarrasItf.Generar("12");

        // Inicio (4 angostos) + 1 en barras (WNNNW) intercalado con 2 en espacios (NWNNW) + fin (ancho, angosto, angosto).
        int[] anchos = [1, 1, 1, 1, /* par */ 3, 1, 1, 3, 1, 1, 1, 1, 3, 3, /* fin */ 3, 1, 1];
        Assert.Equal(anchos, barras.Select(b => b.Ancho));
        Assert.All(barras.Select((b, i) => (b, i)), par => Assert.Equal(par.i % 2 == 0, par.b.EsBarra));
    }

    [Fact]
    public void Completa_con_un_cero_los_codigos_de_longitud_impar() =>
        Assert.Equal(CodigoBarrasItf.Generar("0123").Select(b => b.Ancho), CodigoBarrasItf.Generar("123").Select(b => b.Ancho));

    [Theory]
    [InlineData("")]
    [InlineData("12A4")]
    public void Rechaza_lo_que_no_sean_digitos(string codigo) =>
        Assert.Throws<ErrorDominio>(() => CodigoBarrasItf.Generar(codigo));
}

public class LectorCsvPruebas
{
    [Fact]
    public void Lee_comas_comillas_y_saltos_de_linea_dentro_de_comillas()
    {
        var filas = LectorCsv.Leer("sku,nombre,nota\r\n1,\"Blusa, roja\",\"dice \"\"hola\"\"\"\r\n\r\n2,Jean,\"dos\nlíneas\"\r\n");

        Assert.Equal(2, filas.Count);
        Assert.Equal("Blusa, roja", filas[0]["nombre"]);
        Assert.Equal("dice \"hola\"", filas[0]["nota"]);
        Assert.Equal("dos\nlíneas", filas[1]["nota"]);
    }

    [Fact]
    public void Rechaza_filas_con_columnas_de_mas_o_de_menos() =>
        Assert.Throws<ErrorDominio>(() => LectorCsv.Leer("a,b\n1,2,3\n"));

    [Fact]
    public void El_archivo_semilla_de_productos_es_valido()
    {
        var filas = LectorCsv.Leer(File.ReadAllText(Path.Combine(CarpetaDatos(), "productos.csv")));

        Assert.True(filas.Count >= 80, $"Se esperaban al menos 80 productos y hay {filas.Count}.");
        Assert.Equal(filas.Count, filas.Select(f => f["sku"]).Distinct().Count());
        Assert.Equal(5, filas.Count(f => f["es_demo"] == "false"));
        Assert.All(filas, f =>
        {
            var precio = decimal.Parse(f["precio"], CultureInfo.InvariantCulture);
            Assert.True(precio > 0, $"Precio inválido en {f["sku"]}");
            Assert.True(decimal.Parse(f["peso_kg"], CultureInfo.InvariantCulture) > 0, $"Peso inválido en {f["sku"]}");
            if (f["precio_anterior"] != "")
            {
                // El descuento declarado debe coincidir con los dos precios (tolerancia de un punto por redondeo).
                var anterior = decimal.Parse(f["precio_anterior"], CultureInfo.InvariantCulture);
                var descuentoReal = (1 - precio / anterior) * 100;
                Assert.InRange(descuentoReal - int.Parse(f["descuento_pct"]), -1m, 1m);
            }
        });
    }

    private static string CarpetaDatos()
    {
        for (var carpeta = new DirectoryInfo(AppContext.BaseDirectory); carpeta is not null; carpeta = carpeta.Parent)
            if (File.Exists(Path.Combine(carpeta.FullName, "data", "productos.csv")))
                return Path.Combine(carpeta.FullName, "data");
        throw new DirectoryNotFoundException("No se encontró la carpeta data/ subiendo desde la carpeta de pruebas.");
    }
}

public class FiltroProductosPruebas
{
    private static readonly Producto[] Catalogo =
    [
        new() { Sku = "1", Nombre = "Camisa", Marca = "Pat Primo" },
        new() { Sku = "2", Nombre = "Jean", Marca = "Pat Primo" },
        new() { Sku = "3", Nombre = "Zapatos", Marca = "Amanda" },
    ];

    [Theory]
    [InlineData("Pat Primo", 2)]
    [InlineData("pat primo", 2)]
    [InlineData("  AMANDA  ", 1)]
    public void Por_marca_deja_solo_los_productos_de_esa_marca_sin_distinguir_mayusculas_ni_espacios(string marca, int esperados) =>
        Assert.Equal(esperados, Catalogo.AsQueryable().PorMarca(marca).Count());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Por_marca_sin_marca_devuelve_todo_el_catalogo(string? marca) =>
        Assert.Equal(Catalogo.Length, Catalogo.AsQueryable().PorMarca(marca).Count());

    [Fact]
    public void Por_marca_inexistente_devuelve_una_lista_vacia() =>
        Assert.Empty(Catalogo.AsQueryable().PorMarca("Marca que no existe"));
}
