using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Agents;

public class AgentOptions
{
    public const string SectionName = "Agent";

    public int MaxIterations { get; set; } = 5;
    public int MaxConversationHistory { get; set; } = 20;
    public bool EnableToolUse { get; set; } = true;
    public string SystemPromptTemplate { get; set; } = string.Empty;
}