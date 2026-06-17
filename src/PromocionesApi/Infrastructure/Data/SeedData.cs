using PromocionesApi.Domain.Entities;
using PromocionesApi.Domain.Enums;

namespace PromocionesApi.Infrastructure.Data;

public static class SeedData
{
    public static void Initialize(AppDbContext db)
    {
        if (db.Promociones.Any()) return;

        var promo1Id = Guid.NewGuid();
        var promo2Id = Guid.NewGuid();

        db.Promociones.AddRange(
            new Promocion
            {
                Id = promo1Id,
                Nombre = "Residencial Los Pinos",
                Descripcion = "Promoción de obra nueva en pleno centro de Madrid. Calidades premium y zonas comunes.",
                Localidad = "Madrid",
                Provincia = "Madrid",
                CodigoPostal = "28001",
                FechaEntrega = new DateOnly(2027, 6, 1),
                PrecioDesde = 285_000m,
                Estado = EstadoPromocion.EnComercializacion,
                CreadoEn = DateTime.UtcNow,
                ModificadoEn = DateTime.UtcNow,
                Pisos =
                [
                    new Piso { Id = Guid.NewGuid(), Referencia = "1A", Planta = 1, Puerta = "A", Dormitorios = 2, Banos = 1, SuperficieUtil = 65m, SuperficieConstruida = 75m, Precio = 285_000m, Orientacion = "Sur",   Estado = EstadoPiso.Disponible },
                    new Piso { Id = Guid.NewGuid(), Referencia = "1B", Planta = 1, Puerta = "B", Dormitorios = 3, Banos = 2, SuperficieUtil = 90m, SuperficieConstruida = 105m, Precio = 380_000m, Orientacion = "Norte",  Estado = EstadoPiso.Reservado  },
                    new Piso { Id = Guid.NewGuid(), Referencia = "2A", Planta = 2, Puerta = "A", Dormitorios = 2, Banos = 1, SuperficieUtil = 65m, SuperficieConstruida = 75m, Precio = 295_000m, Orientacion = "Sur",   Estado = EstadoPiso.Disponible },
                    new Piso { Id = Guid.NewGuid(), Referencia = "3B", Planta = 3, Puerta = "B", Dormitorios = 4, Banos = 2, SuperficieUtil = 120m, SuperficieConstruida = 138m, Precio = 490_000m, Orientacion = "Sureste", Estado = EstadoPiso.Disponible },
                ]
            },
            new Promocion
            {
                Id = promo2Id,
                Nombre = "Jardines de Sevilla",
                Descripcion = "Pisos de obra nueva con vistas al Guadalquivir y piscina comunitaria.",
                Localidad = "Sevilla",
                Provincia = "Sevilla",
                CodigoPostal = "41001",
                FechaEntrega = new DateOnly(2026, 12, 1),
                PrecioDesde = 210_000m,
                Estado = EstadoPromocion.EnComercializacion,
                CreadoEn = DateTime.UtcNow,
                ModificadoEn = DateTime.UtcNow,
                Pisos =
                [
                    new Piso { Id = Guid.NewGuid(), Referencia = "1A", Planta = 1, Puerta = "A", Dormitorios = 2, Banos = 1, SuperficieUtil = 70m, SuperficieConstruida = 82m, Precio = 210_000m, Orientacion = "Este",  Estado = EstadoPiso.Disponible },
                    new Piso { Id = Guid.NewGuid(), Referencia = "1B", Planta = 1, Puerta = "B", Dormitorios = 3, Banos = 2, SuperficieUtil = 95m, SuperficieConstruida = 110m, Precio = 310_000m, Orientacion = "Oeste", Estado = EstadoPiso.Vendido    },
                ]
            }
        );

        db.SaveChanges();
    }
}
