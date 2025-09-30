using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Tools;

public class ToolResult
{
    public bool IsSuccess { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }

    public static ToolResult Success(string content) => new()
    {
        IsSuccess = true,
        Content = content
    };

    public static ToolResult Error(string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage,
        Content = $"Error: {errorMessage}"
    };
}

public class ToolCallRequest
{
    public string Tool { get; set; } = string.Empty;
    public Dictionary<string, object> Parameters { get; set; } = new();
}