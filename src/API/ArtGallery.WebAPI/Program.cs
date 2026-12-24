using ArtGallery.Application.Contracts;
using ArtGallery.Application.Extensions;
using ArtGallery.Identity.Extensions;
using ArtGallery.Infrastructure.Extensions;
using ArtGallery.Persistence.Extensions;
using ArtGallery.WebAPI.Extensions;
using ArtGallery.WebAPI.Services;
using Prometheus;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure environment variables first
builder.ConfigureEnvironmentVariables();

// Configure enhanced logging (combines both approaches)
builder.ConfigureEnhancedLogging();

// Configure TLS certificates BEFORE any other Kestrel configuration
builder.ConfigureTlsCertificates();

// Configure error alerts and monitoring
builder.ConfigureMonitoring();

// Configure core services
builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddPersistenceServices(builder.Configuration);
builder.Services.AddIdentityServices(builder.Configuration);
builder.Services.UseHttpClientMetrics();

// Configure DataProtection
builder.ConfigureDataProtection();

// Configure additional services
// In-memory only (single instance); add an IDistributedCache (e.g. Redis) to give it a shared second level.
builder.Services.AddHybridCache();
builder.Services.AddScoped<ILoggedInUserService, LoggedInUserService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();
builder.Services.AddApiProblemDetails();
builder.Services.AddSwaggerDocumentation();

// Configure rate limiting
builder.ConfigureRateLimiting();

// Configure OpenTelemetry
builder.ConfigureOpenTelemetry();

// Configure health checks
builder.Services.AddHealthChecks()
    .ForwardToPrometheus();

// Configure CORS
builder.ConfigureCors();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwaggerDocumentation();

    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/swagger"))
        {
            context.Response.Redirect("/docs");
            return;
        }

        await next();
    });
}

app.UseInvariantRequestCulture();
app.UseRequestLogging();

// Exceptions and empty 4xx/5xx responses become ProblemDetails (see ProblemDetailsExtensions).
app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// After UseRouting: these need the selected endpoint (metrics label, CORS and rate-limit metadata).
app.UseHttpMetrics();
app.UseCors(CorsExtensions.PolicyName);
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapDevelopmentMetrics();

try
{
    await app.InitializeDatabasesAsync();

    Log.Information("Starting ArtGallery WebAPI");
    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    // Outermost boundary: record why the process stops, then let it fail with a non-zero exit code.
    Log.Fatal(ex, "ArtGallery WebAPI terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program;
