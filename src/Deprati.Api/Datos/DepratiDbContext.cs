using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Deprati.Api.Datos;

public class DepratiDbContext(DbContextOptions<DepratiDbContext> options) : DbContext(options)
{
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Marca> Marcas => Set<Marca>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Local> Locales => Set<Local>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<Cupon> Cupones => Set<Cupon>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<MovimientoSaldo> Movimientos => Set<MovimientoSaldo>();
    public DbSet<TarjetaRegalo> TarjetasRegalo => Set<TarjetaRegalo>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuracion) =>
        configuracion.Properties<decimal>().HavePrecision(18, 2);

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Producto>().HasKey(p => p.Sku);
        modelo.Entity<Producto>().HasIndex(p => p.Categoria);
        modelo.Entity<Marca>().HasKey(m => m.Slug);
        modelo.Entity<Cupon>().HasIndex(c => c.Codigo).IsUnique();
        modelo.Entity<TarjetaRegalo>().HasIndex(t => t.Codigo).IsUnique();
        modelo.Entity<Cliente>().HasMany(c => c.Movimientos).WithOne().HasForeignKey(m => m.ClienteId);
        modelo.Entity<Pedido>().HasMany(p => p.Items).WithOne().HasForeignKey(i => i.PedidoId);
    }

    /// <summary>Elige el motor según BaseDeDatos:Proveedor (Sqlite, SqlServer o PostgreSql).</summary>
    public static void Configurar(DbContextOptionsBuilder opciones, IConfiguration configuracion)
    {
        var proveedor = configuracion["BaseDeDatos:Proveedor"] ?? "Sqlite";
        var cadena = configuracion.GetConnectionString(proveedor)
            ?? throw new InvalidOperationException($"Falta ConnectionStrings:{proveedor} en la configuración.");

        switch (proveedor.ToLowerInvariant())
        {
            case "sqlite": opciones.UseSqlite(cadena); break;
            case "sqlserver": opciones.UseSqlServer(cadena); break;
            case "postgresql": opciones.UseNpgsql(cadena); break;
            default:
                throw new InvalidOperationException(
                    $"BaseDeDatos:Proveedor \"{proveedor}\" no es válido. Usa Sqlite, SqlServer o PostgreSql.");
        }
    }
}
