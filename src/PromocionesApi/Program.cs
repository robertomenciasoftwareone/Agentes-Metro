using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PromocionesApi.Endpoints;
using PromocionesApi.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// ── Base de datos ──────────────────────────────────────────────────────────────
// InMemory para desarrollo; sustituir por UseSqlServer/UseNpgsql en producción
// La connection string se leerá desde Key Vault + Managed Identity, nunca hardcodeada
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseInMemoryDatabase("PromocionesDb"));

// ── OpenAPI ────────────────────────────────────────────────────────────────────
builder.Services.AddOpenApi();

// ── Serialización: enums como strings ─────────────────────────────────────────
builder.Services.ConfigureHttpJsonOptions(opt =>
    opt.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ── ProblemDetails (RFC 9457) ─────────────────────────────────────────────────
builder.Services.AddProblemDetails();

// ── Rate Limiting (OWASP A05 — Security Misconfiguration) ─────────────────────
builder.Services.AddRateLimiter(opt =>
{
    opt.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter("api", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 10,
        }));
    opt.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

var app = builder.Build();

// ── Seed ───────────────────────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    SeedData.Initialize(db);
}

// ── Middleware ─────────────────────────────────────────────────────────────────
app.UseExceptionHandler();
app.UseStatusCodePages();

// Cabeceras de seguridad básicas (OWASP A05)
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    ctx.Response.Headers.Append("X-Frame-Options", "DENY");
    ctx.Response.Headers.Append("Referrer-Policy", "no-referrer");
    ctx.Response.Headers.Append("X-Permitted-Cross-Domain-Policies", "none");
    await next();
});

app.UseHttpsRedirection();
app.UseRateLimiter();

// ── OpenAPI (solo en desarrollo) ───────────────────────────────────────────────
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// ── Endpoints ──────────────────────────────────────────────────────────────────
app.MapPromocionesEndpoints();
app.MapPisosEndpoints();

app.Run();
