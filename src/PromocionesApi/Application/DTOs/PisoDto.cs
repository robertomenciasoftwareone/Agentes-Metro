namespace PromocionesApi.Application.DTOs;

public record PisoResponse(
    Guid Id,
    Guid PromocionId,
    string Referencia,
    int Planta,
    string Puerta,
    int Dormitorios,
    int Banos,
    decimal SuperficieUtil,
    decimal SuperficieConstruida,
    decimal Precio,
    string Estado,
    string Orientacion);

public record CreatePisoRequest(
    string Referencia,
    int Planta,
    string Puerta,
    int Dormitorios,
    int Banos,
    decimal SuperficieUtil,
    decimal SuperficieConstruida,
    decimal Precio,
    string Orientacion);

public record UpdatePisoEstadoRequest(string Estado);
