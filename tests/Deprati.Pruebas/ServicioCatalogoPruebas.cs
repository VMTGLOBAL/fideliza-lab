using Deprati.Dominio;

namespace Deprati.Pruebas;

public class ServicioCatalogoPruebas
{
    private readonly RepositorioCatalogoEnMemoria _repositorio = new();
    private readonly ServicioCatalogo _servicio;

    public ServicioCatalogoPruebas()
    {
        _servicio = new ServicioCatalogo(_repositorio);
        _repositorio.Productos.AddRange(
        [
            new Producto { Sku = "D-1", Nombre = "Zapatos de ejemplo", Marca = "Nike", Categoria = "Mujeres", EsDemo = true },
            new Producto { Sku = "R-2", Nombre = "Blusa lisa", Marca = "Chaps", Categoria = "Mujeres" },
            new Producto { Sku = "R-1", Nombre = "Abrigo largo", Marca = "Nike", Categoria = "Hombres" },
        ]);
        _repositorio.Locales.AddRange(
        [
            new Local { Id = 2, Nombre = "Deprati Mall del Sol", Ciudad = "Guayaquil" },
            new Local { Id = 1, Nombre = "Deprati Quicentro", Ciudad = "Quito" },
        ]);
    }

    [Fact]
    public async Task Las_categorias_se_listan_ordenadas_por_id()
    {
        _repositorio.Categorias.AddRange([new Categoria { Id = "b" }, new Categoria { Id = "a" }]);

        var categorias = await _servicio.ListarCategoriasAsync();

        Assert.Equal(["a", "b"], categorias.Select(c => c.Id));
    }

    [Fact]
    public async Task Las_marcas_se_listan_ordenadas_por_nombre()
    {
        _repositorio.Marcas.AddRange([new Marca { Nombre = "Nike" }, new Marca { Nombre = "Chaps" }]);

        var marcas = await _servicio.ListarMarcasAsync();

        Assert.Equal(["Chaps", "Nike"], marcas.Select(m => m.Nombre));
    }

    [Fact]
    public async Task Los_productos_reales_van_antes_que_los_de_ejemplo_y_luego_por_nombre()
    {
        var productos = await _servicio.ListarProductosAsync(null, null, null);

        Assert.Equal(["R-1", "R-2", "D-1"], productos.Select(p => p.Sku));
    }

    [Theory]
    [InlineData("Mujeres", null, null, "R-2,D-1")]
    [InlineData(null, "  nike ", null, "R-1,D-1")]
    [InlineData(null, null, "BLUSA", "R-2")]
    [InlineData(null, null, "chaps", "R-2")]
    [InlineData("Mujeres", "Nike", null, "D-1")]
    [InlineData(null, null, "   ", "R-1,R-2,D-1")]
    [InlineData(null, null, "no existe", "")]
    public async Task Los_productos_se_filtran_por_categoria_marca_y_texto(string? categoria, string? marca, string? q, string esperados)
    {
        var productos = await _servicio.ListarProductosAsync(categoria, marca, q);

        var skus = string.Join(",", productos.Select(p => p.Sku));
        Assert.Equal(esperados, skus);
    }

    [Fact]
    public async Task Un_producto_existente_se_obtiene_por_su_sku()
    {
        var producto = await _servicio.ObtenerProductoAsync("R-2");

        Assert.NotNull(producto);
        Assert.Equal("Blusa lisa", producto.Nombre);
    }

    [Fact]
    public async Task Un_sku_inexistente_devuelve_null_sin_lanzar_error()
    {
        Assert.Null(await _servicio.ObtenerProductoAsync("NO-EXISTE"));
    }

    [Theory]
    [InlineData(null, "1,2")]
    [InlineData("quito", "1")]
    [InlineData("MALL", "2")]
    [InlineData("  guayaquil  ", "2")]
    [InlineData("cuenca", "")]
    public async Task Los_locales_se_filtran_por_nombre_o_ciudad_y_van_ordenados_por_id(string? q, string esperados)
    {
        var locales = await _servicio.ListarLocalesAsync(q);

        Assert.Equal(esperados, string.Join(",", locales.Select(l => l.Id)));
    }

    [Fact]
    public void El_dominio_sigue_sin_referenciar_Entity_Framework_Core_al_agregar_el_catalogo()
    {
        var referenciados = typeof(ServicioCatalogo).Assembly.GetReferencedAssemblies();

        Assert.NotEmpty(referenciados);
        Assert.DoesNotContain(referenciados,
            a => a.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true);
    }
}
