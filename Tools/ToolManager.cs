using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

namespace AgenticAI.Ollama.Tools;

public interface IToolManager
{
    IEnumerable<IAgentTool> GetAllTools();
    IAgentTool? GetTool(string name);
    string GetToolsDescription();
    Task<string> ExecuteToolAsync(string toolName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default);
}

public class ToolManager : IToolManager
{
    private readonly IEnumerable<IAgentTool> _tools;
    private readonly ILogger<ToolManager> _logger;

    public ToolManager(IEnumerable<IAgentTool> tools, ILogger<ToolManager> logger)
    {
        _tools = tools;
        _logger = logger;
    }

    public IEnumerable<IAgentTool> GetAllTools() => _tools;

    public IAgentTool? GetTool(string name)
    {
        return _tools.FirstOrDefault(t =>
            t.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public string GetToolsDescription()
    {
        if (!_tools.Any())
        {
            return "No tools available.";
        }

        var descriptions = _tools.Select(t => $"- **{t.Name}**: {t.Description}");
        return "Available tools:\n" + string.Join("\n", descriptions);
    }

    public async Task<string> ExecuteToolAsync(string toolName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Executing tool: {ToolName}", toolName);

        var tool = GetTool(toolName);
        if (tool == null)
        {
            var availableTools = string.Join(", ", _tools.Select(t => t.Name));
            return ToolResult.Error($"Tool '{toolName}' not found. Available tools: {availableTools}").Content;
        }

        try
        {
            var result = await tool.ExecuteAsync(parameters, cancellationToken);
            _logger.LogDebug("Tool {ToolName} executed successfully", toolName);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing tool {ToolName}", toolName);
            return ToolResult.Error($"Tool execution failed: {ex.Message}").Content;
        }
    }
}