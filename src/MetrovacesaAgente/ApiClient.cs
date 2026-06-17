using System.Net.Http.Json;
using System.Text.Json;

namespace MetrovacesaAgente;

/// <summary>
/// Cliente HTTP para la API de Promociones (http://localhost:5000).
/// Todos los métodos devuelven el JSON de respuesta como string,
/// que el agente puede interpretar directamente.
/// </summary>
public sealed class PromocionesApiClient(HttpClient http)
{
    public async Task<string> ListarPromocionesAsync(
        string? localidad = null,
        string? provincia = null,
        decimal? precioMaxDesde = null,
        string? estado = null)
    {
        var qs = BuildQs(
            ("localidad", localidad),
            ("provincia", provincia),
            ("precioMaxDesde", precioMaxDesde?.ToString()),
            ("estado", estado));

        var resp = await http.GetAsync($"/api/promociones{qs}");
        return await resp.Content.ReadAsStringAsync();
    }

    public async Task<string> ObtenerPromocionAsync(Guid id)
    {
        var resp = await http.GetAsync($"/api/promociones/{id}");
        return await resp.Content.ReadAsStringAsync();
    }

    public async Task<string> ListarPisosAsync(
        Guid promocionId,
        string? estado = null,
        int? dormitoriosMin = null,
        decimal? precioMax = null)
    {
        var qs = BuildQs(
            ("estado", estado),
            ("dormitoriosMin", dormitoriosMin?.ToString()),
            ("precioMax", precioMax?.ToString()));

        var resp = await http.GetAsync($"/api/promociones/{promocionId}/pisos{qs}");
        return await resp.Content.ReadAsStringAsync();
    }

    public async Task<string> CambiarEstadoPisoAsync(Guid promocionId, Guid pisoId, string estado)
    {
        var resp = await http.PatchAsJsonAsync(
            $"/api/promociones/{promocionId}/pisos/{pisoId}/estado",
            new { estado });
        return await resp.Content.ReadAsStringAsync();
    }

    private static string BuildQs(params (string key, string? value)[] pairs)
    {
        var parts = pairs
            .Where(p => p.value is not null)
            .Select(p => $"{Uri.EscapeDataString(p.key)}={Uri.EscapeDataString(p.value!)}");
        var qs = string.Join("&", parts);
        return qs.Length > 0 ? "?" + qs : string.Empty;
    }
}
