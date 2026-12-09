using Deprati.Dominio;

namespace Deprati.Pruebas;

public class ServicioNotificacionesPruebas
{
    private static readonly DateTime Hoy = new(2026, 5, 20, 10, 0, 0, DateTimeKind.Utc);

    private static Notificacion Aviso(int id, bool nueva) =>
        new() { Id = id, Titulo = $"Aviso {id}", Tipo = "Promo", Fecha = Hoy, Nueva = nueva };

    private static (ServicioNotificaciones Servicio, RepositorioNotificacionesEnMemoria Repositorio) Preparar(
        params Notificacion[] notificaciones)
    {
        var repositorio = new RepositorioNotificacionesEnMemoria();
        repositorio.Notificaciones.AddRange(notificaciones);
        return (new ServicioNotificaciones(repositorio), repositorio);
    }

    [Fact]
    public async Task Listar_devuelve_las_notificaciones_ordenadas_por_id()
    {
        var (servicio, _) = Preparar(Aviso(3, true), Aviso(1, false), Aviso(2, true));

        var lista = await servicio.ListarAsync();

        Assert.Equal([1, 2, 3], lista.Select(n => n.Id));
    }

    [Fact]
    public async Task Listar_sin_notificaciones_devuelve_una_lista_vacia()
    {
        var (servicio, _) = Preparar();

        Assert.Empty(await servicio.ListarAsync());
    }

    [Fact]
    public async Task Marcar_leidas_deja_todas_las_notificaciones_como_no_nuevas()
    {
        var (servicio, repositorio) = Preparar(Aviso(1, true), Aviso(2, false), Aviso(3, true));

        await servicio.MarcarLeidasAsync();

        Assert.All(repositorio.Notificaciones, n => Assert.False(n.Nueva));
        Assert.Equal(3, repositorio.Notificaciones.Count);
    }

    [Fact]
    public async Task Eliminar_una_notificacion_existente_la_borra_y_devuelve_true()
    {
        var (servicio, repositorio) = Preparar(Aviso(1, true), Aviso(2, true));

        var eliminada = await servicio.EliminarAsync(1);

        Assert.True(eliminada);
        Assert.Equal([2], repositorio.Notificaciones.Select(n => n.Id));
    }

    [Fact]
    public async Task Eliminar_una_notificacion_inexistente_devuelve_false_y_no_borra_nada()
    {
        var (servicio, repositorio) = Preparar(Aviso(1, true), Aviso(2, true));

        var eliminada = await servicio.EliminarAsync(99);

        Assert.False(eliminada);
        Assert.Equal(2, repositorio.Notificaciones.Count);
    }
}
