using KanbanCord.DiscordApplication.Extensions;
using NetCord.Hosting.Services;
using OpenTelemetry.Metrics;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

builder.Host
    .UseDefaultServiceProvider()
    .UseSerilog((context, config) =>
    {
        config.ReadFrom.Configuration(context.Configuration);

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
            config.WriteTo.OpenTelemetry(o =>
            {
                o.Endpoint = otlpEndpoint;
                o.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = context.Configuration["OTEL_SERVICE_NAME"] ?? "kanbancord"
                };
            });
    });

if (!string.IsNullOrWhiteSpace(otlpEndpoint))
{
    builder.Services.AddOpenTelemetry()
        .WithMetrics(metrics => metrics
            .AddMeter("NetCord.Gateway*")
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddOtlpExporter());
}

builder.Services.AddHostDependencies();

var app = builder.Build();

app.AddModules(typeof(Program).Assembly);

app.MapHealthChecks("/health");

await app.RunAsync();
