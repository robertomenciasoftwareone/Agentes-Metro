using PromocionesApi.Domain.Enums;

namespace PromocionesApi.Domain.Entities;

public class Piso
{
    public Guid Id { get; set; }
    public Guid PromocionId { get; set; }
    public string Referencia { get; set; } = string.Empty;
    public int Planta { get; set; }
    public string Puerta { get; set; } = string.Empty;
    public int Dormitorios { get; set; }
    public int Banos { get; set; }
    public decimal SuperficieUtil { get; set; }
    public decimal SuperficieConstruida { get; set; }
    public decimal Precio { get; set; }
    public EstadoPiso Estado { get; set; }
    public string Orientacion { get; set; } = string.Empty;

    public Promocion Promocion { get; set; } = null!;
}
