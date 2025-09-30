using AgenticAI.Ollama.Agents;
using AgenticAI.Ollama.Cofiguration;
using AgenticAI.Ollama.Services;
using AgenticAI.Ollama.Tools;
using AgenticAI.Ollama.Tools.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// Configure options
builder.Services.Configure<OllamaOptions>(
    builder.Configuration.GetSection(OllamaOptions.SectionName));
builder.Services.Configure<AgentOptions>(
    builder.Configuration.GetSection(AgentOptions.SectionName));

// Register core services
builder.Services.AddHttpClient<IOllamaService, OllamaService>();

// Register existing tools
builder.Services.AddSingleton<IAgentTool, CalculatorTool>();
builder.Services.AddSingleton<IAgentTool, FileSystemTool>();

// Register localization tools
builder.Services.AddSingleton<IXliffProcessor, XliffProcessor>();
builder.Services.AddSingleton<IAgentTool>(provider => provider.GetService<IXliffProcessor>()!);

builder.Services.AddSingleton<IToolManager, ToolManager>();

// Register agent services
builder.Services.AddSingleton<IToolCallParser, ToolCallParser>();
builder.Services.AddSingleton<IAgent, Agent>();

// Register the specialized localization agent
builder.Services.AddSingleton<ILocalizationAgent, LocalizationAgent>();

// Register the interactive console service
builder.Services.AddHostedService<InteractiveConsoleService>();

// Configure logging
builder.Services.AddLogging(logging =>
{
    logging.AddConsole();
    logging.SetMinimumLevel(LogLevel.Information);
});

var host = builder.Build();

// Test connection before starting interactive mode
var logger = host.Services.GetRequiredService<ILogger<Program>>();
var ollamaService = host.Services.GetRequiredService<IOllamaService>();

try
{
    logger.LogInformation("🔧 Starting AI Agent with Localization Support...");
    var isHealthy = await ollamaService.IsHealthyAsync();
    if (!isHealthy)
    {
        logger.LogError("❌ Ollama is not responding. Please ensure 'ollama serve' is running.");
        logger.LogInformation("To start Ollama: Open a terminal and run 'ollama serve'");
        return;
    }

    logger.LogInformation("✅ Ollama connection verified!");
    logger.LogInformation("🌐 Localization Agent ready for XLIFF processing!");

    // Start the interactive application
    await host.RunAsync();
}
catch (Exception ex)
{
    logger.LogError(ex, "❌ Failed to start AI Agent");
}