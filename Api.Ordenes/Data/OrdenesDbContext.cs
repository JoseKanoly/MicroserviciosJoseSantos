using Api.Ordenes.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Ordenes.Data;

public class OrdenesDbContext : DbContext
{
    public DbSet<ProductoOrden> ProductosOrdenes => Set<ProductoOrden>();

    public OrdenesDbContext(DbContextOptions<OrdenesDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductoOrden>(entity =>
        {
            entity.ToTable("ProductosOrdenes");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.NombreProducto).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Cantidad).IsRequired();
            entity.Property(x => x.Estado).IsRequired().HasMaxLength(50);
            entity.Property(x => x.FechaCreacion).IsRequired();
            entity.Property(x => x.FechaModificacion).IsRequired();
        });
    }
}