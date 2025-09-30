using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Services;

public class ChatMessage
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public class OllamaGenerateRequest
{
    public string Model { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public bool Stream { get; set; } = false;
    public OllamaRequestOptions? Options { get; set; }
}

public class OllamaChatRequest
{
    public string Model { get; set; } = string.Empty;
    public List<ChatMessage> Messages { get; set; } = new();
    public bool Stream { get; set; } = false;
    public OllamaRequestOptions? Options { get; set; }
}

public class OllamaRequestOptions
{
    public double Temperature { get; set; }
    public int NumPredict { get; set; } // This is max_tokens in Ollama
}

public class OllamaGenerateResponse
{
    public string Model { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Response { get; set; } = string.Empty;
    public bool Done { get; set; }
}

public class OllamaChatResponse
{
    public string Model { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ChatMessage Message { get; set; } = new();
    public bool Done { get; set; }
}