using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using AgenticAI.Ollama.Services;

namespace AgenticAI.Ollama.Agents;

public interface IAgent
{
    Task<string> ProcessAsync(string input, CancellationToken cancellationToken = default);
    Task<string> ProcessAsync(string input, string? model = null, CancellationToken cancellationToken = default);
    void ClearHistory();
    List<ChatMessage> GetConversationHistory();
}