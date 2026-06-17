using PromocionesApi.Domain.Enums;

namespace PromocionesApi.Domain.Entities;

public class Promocion
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public string Localidad { get; set; } = string.Empty;
    public string Provincia { get; set; } = string.Empty;
    public string CodigoPostal { get; set; } = string.Empty;
    public DateOnly? FechaEntrega { get; set; }
    public EstadoPromocion Estado { get; set; }
    public decimal PrecioDesde { get; set; }
    public DateTime CreadoEn { get; set; }
    public DateTime ModificadoEn { get; set; }

    public ICollection<Piso> Pisos { get; set; } = new List<Piso>();
}
