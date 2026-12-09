using Deprati.Dominio;

namespace Deprati.Pruebas;

/// <summary>
/// Doble de prueba del puerto <see cref="IRepositorioTarjetasRegalo"/>: guarda todo en listas, sin base de datos.
/// <see cref="Existentes"/> son las tarjetas ya emitidas (se llenan desde la prueba) y <see cref="Guardadas"/>
/// permite comprobar qué tarjetas se persistieron durante la prueba.
/// </summary>
public class RepositorioTarjetasRegaloEnMemoria(Cliente cliente) : IRepositorioTarjetasRegalo
{
    public List<TarjetaRegalo> Existentes { get; } = [];
    public List<TarjetaRegalo> Guardadas { get; } = [];

    public Task<Cliente> ObtenerClienteDemoAsync() => Task.FromResult(cliente);

    public Task<List<TarjetaRegalo>> ListarAsync() =>
        Task.FromResult(Existentes.Concat(Guardadas).OrderByDescending(t => t.Id).ToList());

    public Task GuardarAsync(TarjetaRegalo tarjeta)
    {
        Guardadas.Add(tarjeta);
        return Task.CompletedTask;
    }
}
