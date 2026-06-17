namespace PromocionesApi.Application.DTOs;

public record PromocionResponse(
    Guid Id,
    string Nombre,
    string Descripcion,
    string Localidad,
    string Provincia,
    string CodigoPostal,
    DateOnly? FechaEntrega,
    string Estado,
    decimal PrecioDesde,
    int TotalPisos,
    int PisosDisponibles);

public record CreatePromocionRequest(
    string Nombre,
    string Descripcion,
    string Localidad,
    string Provincia,
    string CodigoPostal,
    DateOnly? FechaEntrega,
    decimal PrecioDesde);

public record UpdatePromocionRequest(
    string? Nombre,
    string? Descripcion,
    string? Localidad,
    string? Provincia,
    string? CodigoPostal,
    DateOnly? FechaEntrega,
    decimal? PrecioDesde,
    string? Estado);
