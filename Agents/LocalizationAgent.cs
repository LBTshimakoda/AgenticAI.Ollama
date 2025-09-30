// Agents/LocalizationAgent.cs
using AgenticAI.Ollama.Models.Localization;
using AgenticAI.Ollama.Services;
using AgenticAI.Ollama.Tools.Localization;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Agents
{
    public class LocalizationAgent : ILocalizationAgent
    {
        private readonly IOllamaService _ollamaService;
        private readonly IXliffProcessor _xliffProcessor;
        private readonly ILogger<LocalizationAgent> _logger;
        private readonly List<ChatMessage> _conversationHistory = new();
        private const int MaxIterations = 5;

        public LocalizationAgent(
            IOllamaService ollamaService,
            IXliffProcessor xliffProcessor,
            ILogger<LocalizationAgent> logger)
        {
            _ollamaService = ollamaService;
            _xliffProcessor = xliffProcessor;
            _logger = logger;

            // Initialize with system context
            _conversationHistory.Add(new ChatMessage
            {
                Role = "system",
                Content = GetSystemPrompt()
            });
        }

        public async Task<string> ProcessRequestAsync(string userRequest, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation($"Processing localization request: {userRequest}");

            // Add user message to conversation
            _conversationHistory.Add(new ChatMessage
            {
                Role = "user",
                Content = userRequest
            });

            var iterations = 0;
            var finalResponse = string.Empty;

            while (iterations < MaxIterations)
            {
                iterations++;

                try
                {
                    // Get response from Ollama
                    var response = await _ollamaService.ChatAsync(_conversationHistory, cancellationToken: cancellationToken);

                    _logger.LogInformation($"Agent response (iteration {iterations}): {response}");

                    // Check if agent wants to use tools
                    var toolCall = ExtractToolCall(response);

                    if (toolCall != null)
                    {
                        // Execute the tool
                        var toolResult = await ExecuteToolAsync(toolCall.ToolName, toolCall.Parameters, cancellationToken);

                        // Add tool result to conversation
                        _conversationHistory.Add(new ChatMessage
                        {
                            Role = "assistant",
                            Content = response
                        });

                        _conversationHistory.Add(new ChatMessage
                        {
                            Role = "user",
                            Content = $"Tool result: {toolResult}"
                        });

                        _logger.LogInformation($"Tool '{toolCall.ToolName}' executed successfully");
                    }
                    else
                    {
                        // No tool call, this is the final response
                        finalResponse = response;
                        _conversationHistory.Add(new ChatMessage
                        {
                            Role = "assistant",
                            Content = response
                        });
                        break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error in iteration {iterations}");
                    finalResponse = $"I encountered an error while processing your request: {ex.Message}";
                    break;
                }
            }

            if (iterations >= MaxIterations && string.IsNullOrEmpty(finalResponse))
            {
                finalResponse = "I've reached my maximum thinking iterations. Let me provide what I have so far.";
            }

            _logger.LogInformation($"Completed processing after {iterations} iterations");
            return finalResponse;
        }

        public async Task<QualityReport> AnalyzeProjectAsync(LocalizationProject project, CancellationToken cancellationToken = default)
        {
            _logger.LogInformation($"Analyzing localization project: {project.Name}");

            var consolidatedReport = new QualityReport
            {
                FileName = $"Project: {project.Name}",
                TotalUnits = 0,
                TranslatedUnits = 0,
                ApprovedUnits = 0,
                Issues = new List<QualityIssue>()
            };

            foreach (var filePath in project.FilePaths.Where(File.Exists))
            {
                try
                {
                    if (IsXliffFile(filePath))
                    {
                        var fileReport = await _xliffProcessor.AnalyzeQualityAsync(filePath);

                        // Consolidate metrics
                        consolidatedReport.TotalUnits += fileReport.TotalUnits;
                        consolidatedReport.TranslatedUnits += fileReport.TranslatedUnits;
                        consolidatedReport.ApprovedUnits += fileReport.ApprovedUnits;

                        // Add issues with file context
                        foreach (var issue in fileReport.Issues)
                        {
                            issue.Description = $"[{Path.GetFileName(filePath)}] {issue.Description}";
                            consolidatedReport.Issues.Add(issue);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, $"Failed to analyze file: {filePath}");
                    consolidatedReport.Issues.Add(new QualityIssue
                    {
                        Type = "File Processing Error",
                        Description = $"Could not process {Path.GetFileName(filePath)}: {ex.Message}",
                        Severity = "High",
                        TranslationUnitId = "N/A"
                    });
                }
            }

            _logger.LogInformation($"Project analysis complete. Found {consolidatedReport.Issues.Count} issues across {project.FilePaths.Count} files");
            return consolidatedReport;
        }

        private async Task<string> ExecuteToolAsync(string toolName, Dictionary<string, object> parameters, CancellationToken cancellationToken)
        {
            return toolName.ToLower() switch
            {
                "xliff_processor" => await _xliffProcessor.ExecuteAsync(parameters, cancellationToken),
                _ => $"Unknown tool: {toolName}"
            };
        }

        private ToolCall? ExtractToolCall(string response)
        {
            try
            {
                // Look for JSON tool call pattern
                var startMarker = "```json";
                var endMarker = "```";

                var startIndex = response.IndexOf(startMarker);
                if (startIndex == -1) return null;

                startIndex += startMarker.Length;
                var endIndex = response.IndexOf(endMarker, startIndex);
                if (endIndex == -1) return null;

                var jsonContent = response.Substring(startIndex, endIndex - startIndex).Trim();

                var toolCallData = JsonSerializer.Deserialize<JsonElement>(jsonContent);

                if (toolCallData.TryGetProperty("tool", out var toolElement) &&
                    toolCallData.TryGetProperty("parameters", out var paramsElement))
                {
                    var parameters = new Dictionary<string, object>();

                    if (paramsElement.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var prop in paramsElement.EnumerateObject())
                        {
                            parameters[prop.Name] = prop.Value.GetString() ?? string.Empty;
                        }
                    }

                    return new ToolCall
                    {
                        ToolName = toolElement.GetString() ?? string.Empty,
                        Parameters = parameters
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to parse tool call from response");
            }

            return null;
        }

        private bool IsXliffFile(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLower();
            return extension is ".xliff" or ".xlf";
        }

        private string GetSystemPrompt()
        {
            return @"You are a specialized Localization AI Agent with expertise in translation quality assurance, file format processing, and localization workflows.

Your capabilities include:
- Analyzing XLIFF files for quality issues
- Processing translation units and generating reports  
- Validating file structures and formats
- Providing expert advice on localization best practices

Available tools:
- xliff_processor: Process XLIFF files. Parameters: action (parse|analyze|validate), filePath (string)

When users ask you to work with files, use the appropriate tools. Always provide clear, actionable feedback.

To call a tool, use this format:
```json
{
  ""tool"": ""xliff_processor"",
  ""parameters"": {
    ""action"": ""analyze"",
    ""filePath"": ""/path/to/file.xliff""
  }
}
```

Focus on practical, expert-level guidance that helps with real localization challenges.";
        }

        private class ToolCall
        {
            public string ToolName { get; set; } = string.Empty;
            public Dictionary<string, object> Parameters { get; set; } = new();
        }
    }
}