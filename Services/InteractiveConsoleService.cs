using AgenticAI.Ollama.Agents;
using AgenticAI.Ollama.Tools;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Services;

public class InteractiveConsoleService : BackgroundService
{
    private readonly IAgent _agent;
    private readonly ILocalizationAgent _localizationAgent;
    private readonly ILogger<InteractiveConsoleService> _logger;

    public InteractiveConsoleService(
        IAgent agent,
        ILocalizationAgent localizationAgent,
        ILogger<InteractiveConsoleService> logger)
    {
        _agent = agent;
        _localizationAgent = localizationAgent;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("🤖 AI Agent with Localization Support started!");
        _logger.LogInformation("💡 General: 'what is 15 * 8 + 10?', 'list files in current directory'");
        _logger.LogInformation("🌐 Localization: 'analyze my XLIFF file', '/loc validate test.xliff'");
        _logger.LogInformation("⌨️  Commands: '/loc', '/general', '/clear', '/quit', '/help'\n");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                Console.Write("You: ");
                var input = Console.ReadLine();

                if (string.IsNullOrWhiteSpace(input))
                    continue;

                // Handle special commands
                switch (input.ToLower().Trim())
                {
                    case "/quit":
                    case "/exit":
                        _logger.LogInformation("👋 Goodbye!");
                        return;

                    case "/clear":
                        _agent.ClearHistory();
                        Console.Clear();
                        _logger.LogInformation("🧹 Conversation history cleared!");
                        continue;

                    case "/help":
                        ShowHelp();
                        continue;

                    case "/history":
                        ShowHistory();
                        continue;
                }

                // Handle direct tool commands (bypass AI interpretation)
                if (input.StartsWith("/tool"))
                {
                    await HandleDirectToolCommand(input, stoppingToken);
                    continue;
                }

                // Process with appropriate agent
                Console.WriteLine();
                var startTime = DateTime.UtcNow;
                string response;
                string agentUsed;

                if (input.StartsWith("/loc ", StringComparison.OrdinalIgnoreCase))
                {
                    // Explicit localization command
                    var request = input.Substring(5);
                    response = await _localizationAgent.ProcessRequestAsync(request, stoppingToken);
                    agentUsed = "🌐 Localization";
                }
                else if (input.StartsWith("/general ", StringComparison.OrdinalIgnoreCase))
                {
                    // Explicit general command
                    var request = input.Substring(9);
                    response = await _agent.ProcessAsync(request, stoppingToken);
                    agentUsed = "🔧 General";
                }
                else
                {
                    // Auto-detect agent based on content
                    if (IsLocalizationRequest(input))
                    {
                        response = await _localizationAgent.ProcessRequestAsync(input, stoppingToken);
                        agentUsed = "🌐 Localization (auto-detected)";
                    }
                    else
                    {
                        response = await _agent.ProcessAsync(input, stoppingToken);
                        agentUsed = "🔧 General";
                    }
                }

                var duration = DateTime.UtcNow - startTime;
                Console.WriteLine($"{agentUsed} Agent: {response}");
                Console.WriteLine($"⏱️  Response time: {duration.TotalSeconds:F1}s\n");
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in interactive console");
                Console.WriteLine($"❌ Error: {ex.Message}\n");
            }
        }
    }

    private bool IsLocalizationRequest(string input)
    {
        var localizationKeywords = new[]
        {
            "xliff", "xlf", "translation", "localization", "localize",
            "translate", "quality", "analyze", "validate", "l10n",
            "i18n", "tmx", "translation memory", "bilingual",
            "source", "target", "segment", "trans-unit", "linguistic"
        };

        var inputLower = input.ToLower();
        return localizationKeywords.Any(keyword => inputLower.Contains(keyword));
    }

    private void ShowHelp()
    {
        Console.WriteLine();
        Console.WriteLine("🤖 AI Agent Help:");
        Console.WriteLine();
        Console.WriteLine("AGENT SELECTION:");
        Console.WriteLine("• /loc <request>      - Use localization agent explicitly");
        Console.WriteLine("• /general <request>  - Use general agent explicitly");
        Console.WriteLine("• Auto-detection      - System chooses based on keywords");
        Console.WriteLine();
        Console.WriteLine("GENERAL CAPABILITIES:");
        Console.WriteLine("• Ask questions: 'What is the weather like?'");
        Console.WriteLine("• Use calculator: 'What is 15 * 8 + 10?'");
        Console.WriteLine("• List files: 'Show me files in current directory'");
        Console.WriteLine("• Read files: 'Read the appsettings.json file'");
        Console.WriteLine();
        Console.WriteLine("LOCALIZATION CAPABILITIES:");
        Console.WriteLine("• XLIFF analysis: 'analyze my translation file.xliff'");
        Console.WriteLine("• Quality checking: 'check translation quality'");
        Console.WriteLine("• File validation: 'validate XLIFF structure'");
        Console.WriteLine("• Project reports: 'generate quality report'");
        Console.WriteLine();
        Console.WriteLine("EXAMPLES:");
        Console.WriteLine("• /loc analyze TestData/sample.xliff");
        Console.WriteLine("• /loc validate my XLIFF files");
        Console.WriteLine("• /general calculate square root of 144");
        Console.WriteLine("• analyze translation quality in my files  (auto-detected)");
        Console.WriteLine();
        Console.WriteLine("DIRECT TOOLS:");
        Console.WriteLine("• /tool calculator 2+2");
        Console.WriteLine("• /tool filesystem read appsettings.json");
        Console.WriteLine("• /tool xliff_processor analyze TestData/sample.xliff");
        Console.WriteLine();
        Console.WriteLine("COMMANDS:");
        Console.WriteLine("• /clear    - Reset conversation history");
        Console.WriteLine("• /quit     - Exit application");
        Console.WriteLine("• /help     - Show this help");
        Console.WriteLine("• /history  - Show conversation history");
        Console.WriteLine();
    }

    private void ShowHistory()
    {
        Console.WriteLine();
        Console.WriteLine("📜 Conversation History:");
        var history = _agent.GetConversationHistory();
        foreach (var message in history.Skip(1)) // Skip system message
        {
            var icon = message.Role switch
            {
                "user" => "👤",
                "assistant" => "🤖",
                _ => "ℹ️"
            };
            Console.WriteLine($"{icon} {message.Role}: {message.Content.Substring(0, Math.Min(100, message.Content.Length))}{(message.Content.Length > 100 ? "..." : "")}");
        }
        Console.WriteLine();
    }

    private async Task HandleDirectToolCommand(string input, CancellationToken stoppingToken)
    {
        // Parse: /tool calculator 2+2  or  /tool filesystem read appsettings.json  or  /tool xliff_processor analyze file.xliff
        var parts = input.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
        {
            Console.WriteLine("❌ Usage: /tool <tool_name> <parameters>");
            Console.WriteLine("Examples:");
            Console.WriteLine("  /tool calculator 2+2");
            Console.WriteLine("  /tool filesystem read appsettings.json");
            Console.WriteLine("  /tool xliff_processor analyze TestData/sample.xliff");
            Console.WriteLine("  /tool xliff_processor analyze \"C:\\path with spaces\\file.xliff\" useAI true");
            return;
        }

        var toolName = parts[1];
        var restOfCommand = string.Join(" ", parts.Skip(2));

        // IMPROVED: Parse quoted paths and parameters
        var parsedParams = ParseCommandParameters(restOfCommand);

        Dictionary<string, object> parameters = toolName.ToLower() switch
        {
            "calculator" => new() { { "expression", restOfCommand } },

            "filesystem" when parsedParams.Count > 0 && parsedParams[0].StartsWith("read", StringComparison.OrdinalIgnoreCase) => new()
        {
            { "action", "read" },
            { "path", parsedParams.Count > 1 ? parsedParams[1] : "" }
        },

            "filesystem" when parsedParams.Count > 0 && parsedParams[0].StartsWith("list", StringComparison.OrdinalIgnoreCase) => new()
        {
            { "action", "list" },
            { "path", parsedParams.Count > 1 ? parsedParams[1] : "" }
        },

            "filesystem" => new() { { "action", "read" }, { "path", restOfCommand } },

            "xliff_processor" => ParseXliffProcessorParameters(parsedParams),

            _ => new() { { "input", restOfCommand } }
        };

        try
        {
            // Use reflection to access the tool manager from the agent
            var toolManager = _agent.GetType()
                .GetField("_toolManager", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
                .GetValue(_agent) as IToolManager;

            if (toolManager != null)
            {
                var result = await toolManager.ExecuteToolAsync(toolName, parameters, stoppingToken);
                Console.WriteLine($"🔧 Direct Tool Result ({toolName}):");
                Console.WriteLine($"{result}\n");
            }
            else
            {
                Console.WriteLine("❌ Could not access tool manager");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Tool error: {ex.Message}\n");
            _logger.LogWarning(ex, $"Direct tool command failed: {toolName}");
        }
    }
    // NEW: Helper method to parse command parameters with quote support
    private List<string> ParseCommandParameters(string commandString)
    {
        var parameters = new List<string>();
        var currentParam = new StringBuilder();
        bool inQuotes = false;
        bool inSingleQuotes = false;

        for (int i = 0; i < commandString.Length; i++)
        {
            char c = commandString[i];

            if (c == '"' && !inSingleQuotes)
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (c == '\'' && !inQuotes)
            {
                inSingleQuotes = !inSingleQuotes;
                continue;
            }

            if (c == ' ' && !inQuotes && !inSingleQuotes)
            {
                if (currentParam.Length > 0)
                {
                    parameters.Add(currentParam.ToString());
                    currentParam.Clear();
                }
                continue;
            }

            currentParam.Append(c);
        }

        if (currentParam.Length > 0)
        {
            parameters.Add(currentParam.ToString());
        }

        return parameters;
    }

    // NEW: Helper method to parse xliff_processor specific parameters
    private Dictionary<string, object> ParseXliffProcessorParameters(List<string> parsedParams)
    {
        var parameters = new Dictionary<string, object>();

        if (parsedParams.Count == 0)
        {
            return parameters;
        }

        // First parameter is the action
        var action = parsedParams[0].ToLower();

        // Handle different action formats
        if (action == "analyze" || action == "validate" || action == "parse")
        {
            parameters["action"] = action;

            // Second parameter should be the file path
            if (parsedParams.Count > 1)
            {
                parameters["filePath"] = parsedParams[1];
            }

            // Check for useAI flag in remaining parameters
            for (int i = 2; i < parsedParams.Count; i++)
            {
                if (parsedParams[i].Equals("useAI", StringComparison.OrdinalIgnoreCase) && i + 1 < parsedParams.Count)
                {
                    parameters["useAI"] = parsedParams[i + 1];
                    break;
                }
            }
        }
        else
        {
            // If first param doesn't look like an action, treat it as a file path with default action
            parameters["action"] = "analyze";
            parameters["filePath"] = parsedParams[0];

            // Check for action and useAI in remaining parameters
            for (int i = 1; i < parsedParams.Count; i++)
            {
                if (parsedParams[i].Equals("useAI", StringComparison.OrdinalIgnoreCase) && i + 1 < parsedParams.Count)
                {
                    parameters["useAI"] = parsedParams[i + 1];
                }
            }
        }

        return parameters;
    }
}