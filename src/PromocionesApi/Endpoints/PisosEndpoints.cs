using Microsoft.EntityFrameworkCore;
using PromocionesApi.Application.DTOs;
using PromocionesApi.Domain.Entities;
using PromocionesApi.Domain.Enums;
using PromocionesApi.Infrastructure.Data;

namespace PromocionesApi.Endpoints;

public static class PisosEndpoints
{
    public static IEndpointRouteBuilder MapPisosEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/promociones/{promocionId:guid}/pisos")
            .WithTags("Pisos")
            .WithOpenApi();

        group.MapGet("/", GetByPromocion)
            .WithName("GetPisosByPromocion")
            .WithSummary("Lista los pisos de una promoción");

        group.MapGet("/{pisoId:guid}", GetById)
            .WithName("GetPisoById")
            .WithSummary("Obtiene un piso por su id");

        group.MapPost("/", Create)
            .WithName("CreatePiso")
            .WithSummary("Añade un piso a una promoción");

        group.MapPatch("/{pisoId:guid}/estado", UpdateEstado)
            .WithName("UpdatePisoEstado")
            .WithSummary("Cambia el estado de un piso");

        group.MapDelete("/{pisoId:guid}", Delete)
            .WithName("DeletePiso")
            .WithSummary("Elimina un piso de una promoción");

        return app;
    }

    // GET /api/promociones/{promocionId}/pisos
    private static async Task<IResult> GetByPromocion(
        Guid promocionId,
        AppDbContext db,
        string? estado = null,
        int? dormitoriosMin = null,
        decimal? precioMax = null)
    {
        var promocionExists = await db.Promociones.AnyAsync(p => p.Id == promocionId);
        if (!promocionExists) return Results.NotFound();

        var query = db.Pisos
            .AsNoTracking()
            .Where(p => p.PromocionId == promocionId);

        if (!string.IsNullOrWhiteSpace(estado) && Enum.TryParse<EstadoPiso>(estado, out var estadoEnum))
            query = query.Where(p => p.Estado == estadoEnum);

        if (dormitoriosMin.HasValue)
            query = query.Where(p => p.Dormitorios >= dormitoriosMin.Value);

        if (precioMax.HasValue)
            query = query.Where(p => p.Precio <= precioMax.Value);

        var pisos = await query.OrderBy(p => p.Planta).ThenBy(p => p.Puerta).ToListAsync();

        return Results.Ok(pisos.Select(MapToResponse));
    }

    // GET /api/promociones/{promocionId}/pisos/{pisoId}
    private static async Task<IResult> GetById(Guid promocionId, Guid pisoId, AppDbContext db)
    {
        // Security: siempre se verifica que el piso pertenece a la promoción indicada
        var piso = await db.Pisos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == pisoId && p.PromocionId == promocionId);

        return piso is null ? Results.NotFound() : Results.Ok(MapToResponse(piso));
    }

    // POST /api/promociones/{promocionId}/pisos
    private static async Task<IResult> Create(
        Guid promocionId,
        CreatePisoRequest req,
        AppDbContext db)
    {
        var promocionExists = await db.Promociones.AnyAsync(p => p.Id == promocionId);
        if (!promocionExists) return Results.NotFound();

        var errors = ValidateCreate(req);
        if (errors.Count > 0) return Results.ValidationProblem(errors);

        var piso = new Piso
        {
            Id = Guid.NewGuid(),
            PromocionId = promocionId,
            Referencia = req.Referencia.Trim(),
            Planta = req.Planta,
            Puerta = req.Puerta.Trim(),
            Dormitorios = req.Dormitorios,
            Banos = req.Banos,
            SuperficieUtil = req.SuperficieUtil,
            SuperficieConstruida = req.SuperficieConstruida,
            Precio = req.Precio,
            Orientacion = req.Orientacion?.Trim() ?? string.Empty,
            Estado = EstadoPiso.Disponible
        };

        db.Pisos.Add(piso);
        await db.SaveChangesAsync();

        return Results.CreatedAtRoute(
            "GetPisoById",
            new { promocionId, pisoId = piso.Id },
            MapToResponse(piso));
    }

    // PATCH /api/promociones/{promocionId}/pisos/{pisoId}/estado
    private static async Task<IResult> UpdateEstado(
        Guid promocionId,
        Guid pisoId,
        UpdatePisoEstadoRequest req,
        AppDbContext db)
    {
        // Security: se verifica que el piso pertenece a la promoción antes de modificar
        var piso = await db.Pisos
            .FirstOrDefaultAsync(p => p.Id == pisoId && p.PromocionId == promocionId);

        if (piso is null) return Results.NotFound();

        if (!Enum.TryParse<EstadoPiso>(req.Estado, out var nuevoEstado))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["estado"] = [$"Estado inválido. Valores aceptados: {string.Join(", ", Enum.GetNames<EstadoPiso>())}"]
            });

        piso.Estado = nuevoEstado;
        await db.SaveChangesAsync();

        return Results.Ok(MapToResponse(piso));
    }

    // DELETE /api/promociones/{promocionId}/pisos/{pisoId}
    private static async Task<IResult> Delete(Guid promocionId, Guid pisoId, AppDbContext db)
    {
        // Security: se verifica que el piso pertenece a la promoción antes de eliminar
        var piso = await db.Pisos
            .FirstOrDefaultAsync(p => p.Id == pisoId && p.PromocionId == promocionId);

        if (piso is null) return Results.NotFound();

        db.Pisos.Remove(piso);
        await db.SaveChangesAsync();

        return Results.NoContent();
    }

    private static Dictionary<string, string[]> ValidateCreate(CreatePisoRequest req)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(req.Referencia) || req.Referencia.Length > 50)
            errors["referencia"] = ["La referencia es obligatoria y no puede superar 50 caracteres."];

        if (string.IsNullOrWhiteSpace(req.Puerta))
            errors["puerta"] = ["La puerta es obligatoria."];

        if (req.Dormitorios < 0)
            errors["dormitorios"] = ["El número de dormitorios no puede ser negativo."];

        if (req.Banos < 0)
            errors["banos"] = ["El número de baños no puede ser negativo."];

        if (req.SuperficieUtil <= 0)
            errors["superficieUtil"] = ["La superficie útil debe ser mayor que cero."];

        if (req.SuperficieConstruida <= 0)
            errors["superficieConstruida"] = ["La superficie construida debe ser mayor que cero."];

        if (req.Precio <= 0)
            errors["precio"] = ["El precio debe ser mayor que cero."];

        return errors;
    }

    private static PisoResponse MapToResponse(Piso p) => new(
        p.Id,
        p.PromocionId,
        p.Referencia,
        p.Planta,
        p.Puerta,
        p.Dormitorios,
        p.Banos,
        p.SuperficieUtil,
        p.SuperficieConstruida,
        p.Precio,
        p.Estado.ToString(),
        p.Orientacion);
}
