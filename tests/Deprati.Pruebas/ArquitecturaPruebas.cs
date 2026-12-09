using Deprati.Dominio;

namespace Deprati.Pruebas;

public class ArquitecturaPruebas
{
    [Fact]
    public void El_dominio_no_referencia_ningun_ensamblado_de_Entity_Framework_Core()
    {
        var referenciados = typeof(ServicioPedidos).Assembly.GetReferencedAssemblies();

        // Control: si la lista viniera vacía la prueba pasaría sin comprobar nada.
        Assert.NotEmpty(referenciados);
        Assert.DoesNotContain(referenciados,
            a => a.Name?.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) == true);
    }
}
