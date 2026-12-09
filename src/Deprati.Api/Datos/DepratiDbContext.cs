using System.Data.Common;
using Deprati.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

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

    // SqlState 42P01 (undefined_table en PostgreSQL): la base existe pero faltan las tablas de la app.
    private const string TablaInexistente = "42P01";

    /// <summary>
    /// Crea el esquema si falta, sin borrar nunca nada. EnsureCreated no hace nada cuando la base ya tiene tablas
    /// ajenas a la app (por ejemplo la base postgres de Supabase, con auth y storage); en ese caso, y solo si la
    /// consulta de prueba falla por «tabla inexistente», se crean las tablas de la app. Cualquier otro error
    /// (credenciales, permisos, columnas distintas) se propaga tal cual.
    /// </summary>
    public void CrearEsquema()
    {
        if (Database.EnsureCreated()) return;
        try
        {
            Clientes.AsNoTracking().Any();
        }
        catch (DbException ex) when (ex.SqlState == TablaInexistente)
        {
            Database.GetService<IRelationalDatabaseCreator>().CreateTables();
        }
    }

    /// <summary>
    /// Elige el motor según BaseDeDatos:Proveedor (Sqlite, SqlServer o PostgreSql). La cadena se busca en
    /// ConnectionStrings con el nombre del proveedor, salvo que BaseDeDatos:Conexion indique otro nombre.
    /// </summary>
    public static void Configurar(DbContextOptionsBuilder opciones, IConfiguration configuracion)
    {
        var proveedor = configuracion["BaseDeDatos:Proveedor"] ?? "Sqlite";
        var nombreCadena = configuracion["BaseDeDatos:Conexion"] ?? proveedor;
        var cadena = configuracion.GetConnectionString(nombreCadena)
            ?? throw new InvalidOperationException($"Falta ConnectionStrings:{nombreCadena} en la configuración.");

        switch (proveedor.ToLowerInvariant())
        {
            case "sqlite": opciones.UseSqlite(cadena); break;
            case "sqlserver": opciones.UseSqlServer(cadena); break;
            // Reintenta ante cortes transitorios de red con un servidor remoto.
            case "postgresql": opciones.UseNpgsql(cadena, o => o.EnableRetryOnFailure()); break;
            default:
                throw new InvalidOperationException(
                    $"BaseDeDatos:Proveedor \"{proveedor}\" no es válido. Usa Sqlite, SqlServer o PostgreSql.");
        }
    }
}
