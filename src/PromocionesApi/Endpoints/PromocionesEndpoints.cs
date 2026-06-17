using Microsoft.EntityFrameworkCore;
using PromocionesApi.Application.DTOs;
using PromocionesApi.Domain.Entities;
using PromocionesApi.Domain.Enums;
using PromocionesApi.Infrastructure.Data;

namespace PromocionesApi.Endpoints;

public static class PromocionesEndpoints
{
    public static IEndpointRouteBuilder MapPromocionesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/promociones")
            .WithTags("Promociones")
            .WithOpenApi();

        group.MapGet("/", GetAll)
            .WithName("GetPromociones")
            .WithSummary("Lista promociones con filtros opcionales");

        group.MapGet("/{id:guid}", GetById)
            .WithName("GetPromocionById")
            .WithSummary("Obtiene una promoción por su id");

        group.MapPost("/", Create)
            .WithName("CreatePromocion")
            .WithSummary("Crea una nueva promoción");

        group.MapPut("/{id:guid}", Update)
            .WithName("UpdatePromocion")
            .WithSummary("Actualiza una promoción existente");

        group.MapDelete("/{id:guid}", Delete)
            .WithName("DeletePromocion")
            .WithSummary("Elimina una promoción y todos sus pisos");

        return app;
    }

    // GET /api/promociones
    private static async Task<IResult> GetAll(
        AppDbContext db,
        string? localidad = null,
        string? provincia = null,
        decimal? precioMaxDesde = null,
        string? estado = null)
    {
        var query = db.Promociones
            .AsNoTracking()
            .Include(p => p.Pisos)
            .AsQueryable();

        // Filtros: EF Core genera consultas parametrizadas — sin riesgo de inyección
        if (!string.IsNullOrWhiteSpace(localidad))
            query = query.Where(p => p.Localidad.Contains(localidad));

        if (!string.IsNullOrWhiteSpace(provincia))
            query = query.Where(p => p.Provincia == provincia);

        if (precioMaxDesde.HasValue)
            query = query.Where(p => p.PrecioDesde <= precioMaxDesde.Value);

        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<EstadoPromocion>(estado, out var estadoEnum))
            query = query.Where(p => p.Estado == estadoEnum);

        var promociones = await query
            .OrderBy(p => p.Nombre)
            .ToListAsync();

        return Results.Ok(promociones.Select(MapToResponse));
    }

    // GET /api/promociones/{id}
    private static async Task<IResult> GetById(Guid id, AppDbContext db)
    {
        var promocion = await db.Promociones
            .AsNoTracking()
            .Include(p => p.Pisos)
            .FirstOrDefaultAsync(p => p.Id == id);

        return promocion is null
            ? Results.NotFound()
            : Results.Ok(MapToResponse(promocion));
    }

    // POST /api/promociones
    private static async Task<IResult> Create(CreatePromocionRequest req, AppDbContext db)
    {
        var errors = ValidateCreate(req);
        if (errors.Count > 0)
            return Results.ValidationProblem(errors);

        var promocion = new Promocion
        {
            Id = Guid.NewGuid(),
            Nombre = req.Nombre.Trim(),
            Descripcion = req.Descripcion?.Trim() ?? string.Empty,
            Localidad = req.Localidad.Trim(),
            Provincia = req.Provincia.Trim(),
            CodigoPostal = req.CodigoPostal.Trim(),
            FechaEntrega = req.FechaEntrega,
            PrecioDesde = req.PrecioDesde,
            Estado = EstadoPromocion.EnComercializacion,
            CreadoEn = DateTime.UtcNow,
            ModificadoEn = DateTime.UtcNow
        };

        db.Promociones.Add(promocion);
        await db.SaveChangesAsync();

        return Results.CreatedAtRoute(
            "GetPromocionById",
            new { id = promocion.Id },
            MapToResponse(promocion));
    }

    // PUT /api/promociones/{id}
    private static async Task<IResult> Update(Guid id, UpdatePromocionRequest req, AppDbContext db)
    {
        var promocion = await db.Promociones
            .Include(p => p.Pisos)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (promocion is null) return Results.NotFound();

        if (req.Nombre is not null)
        {
            if (string.IsNullOrWhiteSpace(req.Nombre) || req.Nombre.Length > 200)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                    { ["nombre"] = ["El nombre es obligatorio y no puede superar 200 caracteres."] });
            promocion.Nombre = req.Nombre.Trim();
        }

        if (req.Descripcion is not null)
            promocion.Descripcion = req.Descripcion.Trim();

        if (req.Localidad is not null)
        {
            if (string.IsNullOrWhiteSpace(req.Localidad))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                    { ["localidad"] = ["La localidad no puede estar vacía."] });
            promocion.Localidad = req.Localidad.Trim();
        }

        if (req.Provincia is not null) promocion.Provincia = req.Provincia.Trim();
        if (req.CodigoPostal is not null) promocion.CodigoPostal = req.CodigoPostal.Trim();
        if (req.FechaEntrega.HasValue) promocion.FechaEntrega = req.FechaEntrega;

        if (req.PrecioDesde.HasValue)
        {
            if (req.PrecioDesde.Value <= 0)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                    { ["precioDesde"] = ["El precio debe ser mayor que cero."] });
            promocion.PrecioDesde = req.PrecioDesde.Value;
        }

        if (req.Estado is not null)
        {
            if (!Enum.TryParse<EstadoPromocion>(req.Estado, out var nuevoEstado))
                return Results.ValidationProblem(new Dictionary<string, string[]>
                    { ["estado"] = [$"Estado inválido. Valores: {string.Join(", ", Enum.GetNames<EstadoPromocion>())}"] });
            promocion.Estado = nuevoEstado;
        }

        promocion.ModificadoEn = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Results.Ok(MapToResponse(promocion));
    }

    // DELETE /api/promociones/{id}
    private static async Task<IResult> Delete(Guid id, AppDbContext db)
    {
        var promocion = await db.Promociones.FindAsync(id);
        if (promocion is null) return Results.NotFound();

        db.Promociones.Remove(promocion);
        await db.SaveChangesAsync();

        return Results.NoContent();
    }

    private static Dictionary<string, string[]> ValidateCreate(CreatePromocionRequest req)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(req.Nombre) || req.Nombre.Length > 200)
            errors["nombre"] = ["El nombre es obligatorio y no puede superar 200 caracteres."];

        if (string.IsNullOrWhiteSpace(req.Localidad))
            errors["localidad"] = ["La localidad es obligatoria."];

        if (string.IsNullOrWhiteSpace(req.Provincia))
            errors["provincia"] = ["La provincia es obligatoria."];

        if (string.IsNullOrWhiteSpace(req.CodigoPostal))
            errors["codigoPostal"] = ["El código postal es obligatorio."];

        if (req.PrecioDesde <= 0)
            errors["precioDesde"] = ["El precio debe ser mayor que cero."];

        return errors;
    }

    internal static PromocionResponse MapToResponse(Promocion p) => new(
        p.Id,
        p.Nombre,
        p.Descripcion,
        p.Localidad,
        p.Provincia,
        p.CodigoPostal,
        p.FechaEntrega,
        p.Estado.ToString(),
        p.PrecioDesde,
        p.Pisos.Count,
        p.Pisos.Count(pi => pi.Estado == EstadoPiso.Disponible));
}
