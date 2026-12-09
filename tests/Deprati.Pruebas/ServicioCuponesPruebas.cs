using Deprati.Dominio;

namespace Deprati.Pruebas;

public class ServicioCuponesPruebas
{
    [Fact]
    public async Task Listar_devuelve_los_cupones_del_repositorio_en_el_mismo_orden()
    {
        var repositorio = new RepositorioCuponesEnMemoria();
        repositorio.Cupones.AddRange([
            new Cupon { Id = 1, Codigo = "PRIMERO" },
            new Cupon { Id = 2, Codigo = "SEGUNDO" },
            new Cupon { Id = 3, Codigo = "TERCERO" },
        ]);
        var servicio = new ServicioCupones(repositorio);

        var cupones = await servicio.ListarAsync();

        Assert.Equal(["PRIMERO", "SEGUNDO", "TERCERO"], cupones.Select(c => c.Codigo));
    }

    [Fact]
    public async Task Listar_no_reordena_lo_que_entrega_el_repositorio()
    {
        var repositorio = new RepositorioCuponesEnMemoria();
        repositorio.Cupones.AddRange([
            new Cupon { Id = 3, Codigo = "TERCERO" },
            new Cupon { Id = 1, Codigo = "PRIMERO" },
        ]);
        var servicio = new ServicioCupones(repositorio);

        var cupones = await servicio.ListarAsync();

        Assert.Equal([3, 1], cupones.Select(c => c.Id));
    }

    [Fact]
    public async Task Listar_con_el_repositorio_vacio_devuelve_una_lista_vacia()
    {
        var servicio = new ServicioCupones(new RepositorioCuponesEnMemoria());

        var cupones = await servicio.ListarAsync();

        Assert.Empty(cupones);
    }
}
