using Agentic.Factory;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.DevUI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

const string SourceName = "OpenTelemetryAspire.ConsoleApp";
const string ServiceName = "AgentOpenTelemetry";

// Configure OpenTelemetry for Aspire dashboard
var otlpEndpoint = "http://localhost:19054";

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
// In project file Sdk="Microsoft.NET.Sdk" replaced by "Sdk="Microsoft.NET.Sdk.Web"

// TODO try this logging
builder.Services.AddHttpClient().AddLogging();

builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(ServiceName, serviceVersion: "1.0.0")
        .AddAttributes(new Dictionary<string, object>
        {
            ["service.instance.id"] = Environment.MachineName,
            ["deployment.environment"] = "development"
        }))
    .WithTracing(t => t
        .AddSource(SourceName)
        .AddSource("Microsoft.Agents.AI")
        .AddHttpClientInstrumentation())
    .WithMetrics(m => m
        .AddMeter(SourceName)
        .AddMeter("Microsoft.Agents.AI")
        .AddMeter("Microsoft.Extensions.AI")
        .AddMeter("System.Net.Http")
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation());

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true; 
    o.TimestampFormat = "HH:mm:ss "; 
    o.IncludeScopes = false; 
});
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddOpenTelemetry(o =>
{
    o.IncludeScopes = true;
    o.IncludeFormattedMessage = true;
});

var serviceProvider = builder.Services.BuildServiceProvider();
var loggerFactory = serviceProvider.GetRequiredService<ILoggerFactory>();
var appLogger = loggerFactory.CreateLogger<Program>();

AgentFactory.LoggerFactory = loggerFactory;

List<string> agents = ["football news agent"]; 

foreach (var agentName in agents)
{
    appLogger.LogInformation("Register agent: " + agentName);

    var agent = await AgentFactory.CreateNamedAgentAsync(agentName);
    builder.AddAIAgent(agentName, (sp, key) => agent);
}

builder.Services.AddOpenAIResponses();
builder.Services.AddOpenAIConversations();

var app = builder.Build();

app.UseHttpsRedirection();
app.MapOpenAIResponses();
app.MapOpenAIConversations();

if (builder.Environment.IsDevelopment())
{
    app.MapDevUI();
}

app.Run();