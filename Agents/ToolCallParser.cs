using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using AgenticAI.Ollama.Tools;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgenticAI.Ollama.Agents;

public interface IToolCallParser
{
    bool TryParseToolCall(string response, out ToolCallRequest? toolCall);
}

public class ToolCallParser : IToolCallParser
{
    private readonly ILogger<ToolCallParser> _logger;

    public ToolCallParser(ILogger<ToolCallParser> logger)
    {
        _logger = logger;
    }

    public bool TryParseToolCall(string response, out ToolCallRequest? toolCall)
    {
        toolCall = null;

        if (string.IsNullOrWhiteSpace(response))
            return false;

        try
        {
            // Method 1: Look for clean JSON object
            var jsonMatch = ExtractJson(response);
            if (jsonMatch != null)
            {
                toolCall = ParseJsonToolCall(jsonMatch);
                if (toolCall != null)
                {
                    _logger.LogDebug("Successfully parsed tool call: {ToolName}", toolCall.Tool);
                    return true;
                }
            }

            // Method 2: Look for structured text patterns
            toolCall = ParseTextualToolCall(response);
            if (toolCall != null)
            {
                _logger.LogDebug("Successfully parsed textual tool call: {ToolName}", toolCall.Tool);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error parsing tool call from response: {Response}", response.Substring(0, Math.Min(200, response.Length)));
            return false;
        }
    }

    private string? ExtractJson(string text)
    {
        // Find JSON object boundaries
        var openBrace = text.IndexOf('{');
        if (openBrace == -1) return null;

        var closeBrace = text.LastIndexOf('}');
        if (closeBrace == -1 || closeBrace <= openBrace) return null;

        return text.Substring(openBrace, closeBrace - openBrace + 1);
    }

    private ToolCallRequest? ParseJsonToolCall(string json)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;

            if (!root.TryGetProperty("tool", out var toolElement))
                return null;

            var toolName = toolElement.GetString();
            if (string.IsNullOrWhiteSpace(toolName))
                return null;

            var parameters = new Dictionary<string, object>();

            if (root.TryGetProperty("parameters", out var paramsElement))
            {
                foreach (var param in paramsElement.EnumerateObject())
                {
                    object value = param.Value.ValueKind switch
                    {
                        JsonValueKind.String => param.Value.GetString() ?? string.Empty,
                        JsonValueKind.Number => param.Value.GetDouble(),
                        JsonValueKind.True => true,
                        JsonValueKind.False => false,
                        _ => param.Value.ToString() ?? string.Empty
                    };
                    parameters[param.Name] = value;
                }
            }

            return new ToolCallRequest
            {
                Tool = toolName,
                Parameters = parameters
            };
        }
        catch (JsonException ex)
        {
            _logger.LogDebug(ex, "Failed to parse JSON tool call: {Json}", json);
            return null;
        }
    }

    private ToolCallRequest? ParseTextualToolCall(string text)
    {
        // Look for patterns like "use calculator with expression 2+2"
        // or "call filesystem tool to read file.txt"

        var patterns = new[]
        {
            @"use\s+(\w+)\s+(?:with|tool)?\s*(.+)",
            @"call\s+(\w+)\s+tool\s+(.+)",
            @"execute\s+(\w+)\s+(.+)",
            @"run\s+(\w+)\s+(.+)"
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var toolName = match.Groups[1].Value.Trim();
                var paramText = match.Groups[2].Value.Trim();

                // Try to extract parameters from natural language
                var parameters = ExtractParametersFromText(toolName, paramText);

                return new ToolCallRequest
                {
                    Tool = toolName,
                    Parameters = parameters
                };
            }
        }

        return null;
    }

    private Dictionary<string, object> ExtractParametersFromText(string toolName, string paramText)
    {
        var parameters = new Dictionary<string, object>();

        switch (toolName.ToLower())
        {
            case "calculator":
                // Look for mathematical expressions
                parameters["expression"] = paramText;
                break;

            case "filesystem":
                // Look for file paths and actions
                var readMatch = Regex.Match(paramText, @"read\s+(.+)", RegexOptions.IgnoreCase);
                var listMatch = Regex.Match(paramText, @"list\s+(.+)", RegexOptions.IgnoreCase);

                if (readMatch.Success)
                {
                    parameters["action"] = "read";
                    parameters["path"] = readMatch.Groups[1].Value.Trim();
                }
                else if (listMatch.Success)
                {
                    parameters["action"] = "list";
                    parameters["path"] = listMatch.Groups[1].Value.Trim();
                }
                else
                {
                    // Default to read if no action specified
                    parameters["action"] = "read";
                    parameters["path"] = paramText;
                }
                break;

            default:
                // For unknown tools, put everything in a generic parameter
                parameters["input"] = paramText;
                break;
        }

        return parameters;
    }
}