using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Services;

public interface IOllamaService
{
    Task<string> GenerateAsync(string prompt, string? model = null, CancellationToken cancellationToken = default);
    Task<string> ChatAsync(List<ChatMessage> messages, string? model = null, CancellationToken cancellationToken = default);
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
}