using Microsoft.EntityFrameworkCore;
using PromocionesApi.Domain.Entities;

namespace PromocionesApi.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Promocion> Promociones => Set<Promocion>();
    public DbSet<Piso> Pisos => Set<Piso>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Promocion>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Nombre).HasMaxLength(200).IsRequired();
            e.Property(p => p.Localidad).HasMaxLength(100).IsRequired();
            e.Property(p => p.Provincia).HasMaxLength(100).IsRequired();
            e.Property(p => p.CodigoPostal).HasMaxLength(10).IsRequired();
            e.Property(p => p.Descripcion).HasMaxLength(1000);
            e.Property(p => p.PrecioDesde).HasPrecision(18, 2);

            e.HasMany(p => p.Pisos)
             .WithOne(pi => pi.Promocion)
             .HasForeignKey(pi => pi.PromocionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Piso>(e =>
        {
            e.HasKey(p => p.Id);
            e.Property(p => p.Referencia).HasMaxLength(50).IsRequired();
            e.Property(p => p.Puerta).HasMaxLength(10).IsRequired();
            e.Property(p => p.Orientacion).HasMaxLength(20);
            e.Property(p => p.Precio).HasPrecision(18, 2);
            e.Property(p => p.SuperficieUtil).HasPrecision(10, 2);
            e.Property(p => p.SuperficieConstruida).HasPrecision(10, 2);
        });
    }
}
