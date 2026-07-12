using Api.Facturacion.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Facturacion.Data;

public class FacturacionDbContext : DbContext
{
    public DbSet<ProductoFacturado> ProductosFacturados => Set<ProductoFacturado>();

    public FacturacionDbContext(DbContextOptions<FacturacionDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProductoFacturado>(entity =>
        {
            entity.ToTable("ProductosFacturados");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.ProductoId).IsRequired();
            entity.Property(x => x.NombreProducto).IsRequired().HasMaxLength(200);
            entity.Property(x => x.Cantidad).IsRequired();
            entity.Property(x => x.FechaProcesado).IsRequired();
        });
    }
}