#pragma warning disable OPENAI001

using System.Text.Json;
using Azure.AI.Projects;
using Azure.AI.Projects.Agents;
using Azure.AI.Extensions.OpenAI;
using Azure.Identity;
using OpenAI.Responses;
using MetrovacesaAgente;

// ── Configuración ──────────────────────────────────────────────────────────────
const string endpoint   = "https://pruebasmetro-resource.services.ai.azure.com/api/projects/pruebasmetro";
const string agentName  = "NuevoAgente";
const string apiBaseUrl = "http://localhost:5000";

// ── Clientes ───────────────────────────────────────────────────────────────────
var apiClient = new PromocionesApiClient(new HttpClient { BaseAddress = new Uri(apiBaseUrl) });

AIProjectClient projectClient = new(new Uri(endpoint), new AzureCliCredential());

// ── Herramientas (function tools) ─────────────────────────────────────────────
FunctionTool[] tools =
[
    ResponseTool.CreateFunctionTool(
        functionName: "listar_promociones",
        functionDescription: "Lista las promociones inmobiliarias con filtros opcionales.",
        functionParameters: BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "localidad":      { "type": "string",  "description": "Ciudad o localidad" },
            "provincia":      { "type": "string",  "description": "Provincia exacta" },
            "precioMaxDesde": { "type": "number",  "description": "Precio máximo de entrada" },
            "estado":         { "type": "string",  "enum": ["Activa","Vendida","Cancelada"] }
          }
        }
        """),
        strictModeEnabled: false),

    ResponseTool.CreateFunctionTool(
        functionName: "obtener_promocion",
        functionDescription: "Obtiene el detalle completo de una promoción por su ID (GUID).",
        functionParameters: BinaryData.FromString("""
        {
          "type": "object",
          "required": ["id"],
          "properties": {
            "id": { "type": "string", "format": "uuid", "description": "ID de la promoción" }
          }
        }
        """),
        strictModeEnabled: false),

    ResponseTool.CreateFunctionTool(
        functionName: "listar_pisos",
        functionDescription: "Lista los pisos de una promoción con filtros opcionales.",
        functionParameters: BinaryData.FromString("""
        {
          "type": "object",
          "required": ["promocionId"],
          "properties": {
            "promocionId":    { "type": "string",  "format": "uuid" },
            "estado":         { "type": "string",  "enum": ["Disponible","Reservado","Vendido"] },
            "dormitoriosMin": { "type": "integer", "description": "Mínimo de dormitorios" },
            "precioMax":      { "type": "number",  "description": "Precio máximo del piso" }
          }
        }
        """),
        strictModeEnabled: false),

    ResponseTool.CreateFunctionTool(
        functionName: "cambiar_estado_piso",
        functionDescription: "Cambia el estado de un piso (Disponible, Reservado o Vendido).",
        functionParameters: BinaryData.FromString("""
        {
          "type": "object",
          "required": ["promocionId","pisoId","estado"],
          "properties": {
            "promocionId": { "type": "string", "format": "uuid" },
            "pisoId":      { "type": "string", "format": "uuid" },
            "estado":      { "type": "string", "enum": ["Disponible","Reservado","Vendido"] }
          }
        }
        """),
        strictModeEnabled: false),
];

// ── Registrar agente con herramientas ──────────────────────────────────────────
Console.WriteLine("Registrando herramientas en el agente...");
var agentDef = new PromptAgentDefinition(model: "gpt-4o")
{
    Instructions = "Eres un asistente inmobiliario de Metrovacesa. Ayudas a los clientes a buscar promociones y pisos. Responde siempre en español."
};
foreach (var t in tools) agentDef.Tools.Add(t);

var agentVersion = await projectClient.Agents.CreateAgentVersionAsync(
    agentName: agentName, options: new(agentDef));

ProjectResponsesClient responseClient =
    projectClient.OpenAI.GetProjectResponsesClientForAgent(agentVersion.Value.Name);

// ── Loop conversacional ────────────────────────────────────────────────────────
Console.WriteLine("Agente Metrovacesa listo. Escribí 'salir' para terminar.\n");

string? previousResponseId = null;

while (true)
{
    Console.Write("Vos: ");
    var input = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(input) || input.Equals("salir", StringComparison.OrdinalIgnoreCase))
        break;

    try
    {
        var (answer, newId) = await RunTurnAsync(
            input, apiClient, responseClient, previousResponseId);
        previousResponseId = newId;
        Console.WriteLine($"\nAgente: {answer}\n");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"\n[Error] {ex.Message}\n");
    }
}

// ── Lógica de un turno (resuelve tool calls en cadena) ─────────────────────────
async Task<(string text, string? responseId)> RunTurnAsync(
    string userInput,
    PromocionesApiClient api,
    ProjectResponsesClient client,
    string? previousResponseId)
{
    List<ResponseItem> inputItems = [ResponseItem.CreateUserMessageItem(userInput)];
    bool functionCalled;
    ResponseResult response;

    do
    {
        var options = new CreateResponseOptions { PreviousResponseId = previousResponseId };
        foreach (var item in inputItems)
            options.InputItems.Add(item);

        response = await client.CreateResponseAsync(options);
        previousResponseId = response.Id;
        functionCalled = false;
        inputItems.Clear();

        foreach (var item in response.OutputItems)
        {
            inputItems.Add(item);
            if (item is FunctionCallResponseItem fc)
            {
                Console.WriteLine($"  [tool] {fc.FunctionName}({fc.FunctionArguments})");
                var result = await DispatchToolAsync(fc.FunctionName, fc.FunctionArguments, api);
                inputItems.Add(ResponseItem.CreateFunctionCallOutputItem(fc.CallId, result));
                functionCalled = true;
            }
        }
    } while (functionCalled);

    return (response.GetOutputText() ?? "(sin respuesta)", previousResponseId);
}

// ── Dispatcher de herramientas ────────────────────────────────────────────────
async Task<string> DispatchToolAsync(
    string name, BinaryData arguments, PromocionesApiClient api)
{
    using var doc  = JsonDocument.Parse(arguments);
    var       root = doc.RootElement;

    return name switch
    {
        "listar_promociones" => await api.ListarPromocionesAsync(
            localidad:      root.TryStr("localidad"),
            provincia:      root.TryStr("provincia"),
            precioMaxDesde: root.TryDecimal("precioMaxDesde"),
            estado:         root.TryStr("estado")),

        "obtener_promocion" => await api.ObtenerPromocionAsync(
            Guid.Parse(root.GetProperty("id").GetString()!)),

        "listar_pisos" => await api.ListarPisosAsync(
            promocionId:    Guid.Parse(root.GetProperty("promocionId").GetString()!),
            estado:         root.TryStr("estado"),
            dormitoriosMin: root.TryInt("dormitoriosMin"),
            precioMax:      root.TryDecimal("precioMax")),

        "cambiar_estado_piso" => await api.CambiarEstadoPisoAsync(
            promocionId: Guid.Parse(root.GetProperty("promocionId").GetString()!),
            pisoId:      Guid.Parse(root.GetProperty("pisoId").GetString()!),
            estado:      root.GetProperty("estado").GetString()!),

        _ => $"{{\"error\": \"Herramienta desconocida: {name}\"}}"
    };
}

// ── Extensiones de JsonElement ────────────────────────────────────────────────
static class JsonEx
{
    public static string? TryStr(this JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) ? v.GetString() : null;

    public static decimal? TryDecimal(this JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.TryGetDecimal(out var d) ? d : null;

    public static int? TryInt(this JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.TryGetInt32(out var i) ? i : null;
}
