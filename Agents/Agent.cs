using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using AgenticAI.Ollama.Services;
using AgenticAI.Ollama.Tools;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AgenticAI.Ollama.Agents;

public class Agent : IAgent
{
    private readonly IOllamaService _ollama;
    private readonly IToolManager _toolManager;
    private readonly IToolCallParser _parser;
    private readonly AgentOptions _options;
    private readonly ILogger<Agent> _logger;
    private readonly List<ChatMessage> _conversationHistory = new();

    public Agent(
        IOllamaService ollama,
        IToolManager toolManager,
        IToolCallParser parser,
        IOptions<AgentOptions> options,
        ILogger<Agent> logger)
    {
        _ollama = ollama;
        _toolManager = toolManager;
        _parser = parser;
        _options = options.Value;
        _logger = logger;

        InitializeSystemPrompt();
    }

    public Task<string> ProcessAsync(string input, CancellationToken cancellationToken = default) =>
        ProcessAsync(input, null, cancellationToken);

    public async Task<string> ProcessAsync(string input, string? model = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return "Please provide a message or question.";
        }

        _logger.LogInformation("Processing user input: {Input}", input.Substring(0, Math.Min(100, input.Length)));

        // Add user message to history
        AddToHistory("user", input);

        var maxIterations = _options.MaxIterations;
        var currentIteration = 0;

        while (currentIteration < maxIterations)
        {
            try
            {
                // Get response from Ollama
                var response = await _ollama.ChatAsync(_conversationHistory, model, cancellationToken);

                if (string.IsNullOrWhiteSpace(response))
                {
                    return "I apologize, but I didn't receive a proper response. Could you try again?";
                }

                _logger.LogDebug("Ollama response (iteration {Iteration}): {Response}",
                    currentIteration + 1, response.Substring(0, Math.Min(200, response.Length)));

                // Check if this is a tool call
                if (_options.EnableToolUse && _parser.TryParseToolCall(response, out var toolCall))
                {
                    _logger.LogInformation("Tool call detected: {ToolName}", toolCall!.Tool);

                    // Execute the tool
                    var toolResult = await _toolManager.ExecuteToolAsync(
                        toolCall.Tool,
                        toolCall.Parameters,
                        cancellationToken);

                    // Add both the assistant's tool call and the tool result to history
                    AddToHistory("assistant", response);
                    AddToHistory("user", $"Tool result: {toolResult}");

                    _logger.LogDebug("Tool execution result: {Result}",
                        toolResult.Substring(0, Math.Min(200, toolResult.Length)));
                }
                else
                {
                    // Regular response, add to history and return
                    AddToHistory("assistant", response);
                    _logger.LogInformation("Returning regular response to user");
                    return response;
                }

                currentIteration++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in agent processing (iteration {Iteration})", currentIteration + 1);
                return $"I encountered an error while processing your request: {ex.Message}";
            }
        }

        _logger.LogWarning("Maximum iterations ({MaxIterations}) reached", maxIterations);
        return "I apologize, but I've reached the maximum number of processing steps for this request. Please try rephrasing your question or breaking it into smaller parts.";
    }

    public void ClearHistory()
    {
        _conversationHistory.Clear();
        InitializeSystemPrompt();
        _logger.LogInformation("Conversation history cleared");
    }

    public List<ChatMessage> GetConversationHistory()
    {
        return new List<ChatMessage>(_conversationHistory);
    }

    private void InitializeSystemPrompt()
    {
        var toolsDescription = _toolManager.GetToolsDescription();
        var systemPrompt = _options.SystemPromptTemplate.Replace("{tools_description}", toolsDescription);

        _conversationHistory.Clear();
        _conversationHistory.Add(new ChatMessage
        {
            Role = "system",
            Content = systemPrompt
        });

        _logger.LogDebug("System prompt initialized with {ToolCount} tools", _toolManager.GetAllTools().Count());
    }

    private void AddToHistory(string role, string content)
    {
        _conversationHistory.Add(new ChatMessage
        {
            Role = role,
            Content = content
        });

        // Trim history if it gets too long (keep system message + recent messages)
        if (_conversationHistory.Count > _options.MaxConversationHistory + 1) // +1 for system message
        {
            var systemMessage = _conversationHistory.First();
            var recentMessages = _conversationHistory.Skip(1).TakeLast(_options.MaxConversationHistory).ToList();

            _conversationHistory.Clear();
            _conversationHistory.Add(systemMessage);
            _conversationHistory.AddRange(recentMessages);

            _logger.LogDebug("Trimmed conversation history to {Count} messages", _conversationHistory.Count);
        }
    }
}