using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using UCR.EB.BioMicroscopeAdmin.Backend.Application.Diagnostics;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Api;

/// <summary>Traces, metrics and logs through OpenTelemetry.</summary>
internal static class Observability
{
    /// <summary>
    /// Collects and sends telemetry when OTEL_EXPORTER_OTLP_ENDPOINT is set, as Aspire does; otherwise does
    /// nothing. The standard OTEL_* variables configure the rest.
    /// </summary>
    public static void AddObservability(this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"])) return;

        builder.Logging.AddOpenTelemetry(options => options.IncludeScopes = true);
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(
                builder.Configuration["OTEL_SERVICE_NAME"] ?? "biomicroscope"))
            .WithTracing(tracing => tracing
                .AddSource(Telemetry.Name)
                .AddAspNetCoreInstrumentation(options => options.Filter = context => IsWorthTracing(context.Request.Path))
                .AddHttpClientInstrumentation()
                .AddNpgsql())
            .WithMetrics(metrics => metrics
                .AddMeter(Telemetry.Name)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .UseOtlpExporter();
    }

    /// <summary>
    /// Leaves out what would bury everything else: health checks, static files, the dozens of tiles of each
    /// view, and class connections, which stay open for hours.
    /// </summary>
    private static bool IsWorthTracing(PathString path) =>
        !path.StartsWithSegments("/health") && !path.StartsWithSegments("/media") && !path.StartsWithSegments("/hubs")
        && !Path.HasExtension(path.Value);
}
