using Deprati.Web.Servicios;
using Microsoft.AspNetCore.Components;

namespace Deprati.Web.Components;

/// <summary>Base de las páginas: carga inicial con indicador y captura de errores de la API.</summary>
public abstract class PaginaBase : ComponentBase
{
    [Inject] protected ApiCliente Api { get; set; } = default!;
    [Inject] protected NavigationManager Navegacion { get; set; } = default!;

    protected bool Cargando { get; private set; } = true;
    protected string? Error { get; set; }

    protected virtual Task CargarAsync() => Task.CompletedTask;

    protected override async Task OnInitializedAsync()
    {
        await Ejecutar(CargarAsync);
        Cargando = false;
    }

    /// <summary>Ejecuta una acción contra la API. Si falla, deja el mensaje en Error y devuelve false.</summary>
    protected async Task<bool> Ejecutar(Func<Task> accion)
    {
        Error = null;
        try
        {
            await accion();
            return true;
        }
        catch (ErrorApi error)
        {
            Error = error.Message;
            return false;
        }
    }
}
