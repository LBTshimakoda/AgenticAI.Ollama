# Agentic AI with Localization Tools

An intelligent AI agent system built with .NET 8, Ollama, and Microsoft Extensions that demonstrates agentic workflows and specialized localization quality analysis.

## 🎯 Overview

This project showcases a modern agentic AI architecture combining:
- **General-purpose AI agent** for calculations and file operations
- **Specialized Localization Agent** for XLIFF translation quality analysis
- **Hybrid QA approach** mixing rule-based checks with AI-powered analysis
- **Extensible tool system** for easy capability expansion

## 🚀 Key Features

### Localization Quality Analysis
- ✅ **Rule-based checks**: Tag mismatches, missing translations, number inconsistencies
- ✅ **AI-powered analysis**: Optional semantic quality assessment (Ollama)
- ✅ **Multiple file format support**: XLIFF 1.2 (extensible to JSON, TMX, etc.)
- ✅ **Comprehensive reporting**: Detailed quality reports with severity levels

### Agentic Architecture
- 🤖 **Multi-agent system**: Specialized agents for different domains
- 🔧 **Tool abstraction**: Easy-to-extend IAgentTool interface
- 💬 **Conversational memory**: Full context retention across interactions
- 🔄 **Iterative problem solving**: Agents can use tools multiple times

### Technical Highlights
- **Built with .NET 8** and C# 12
- **Dependency Injection** using Microsoft.Extensions.DependencyInjection
- **Structured logging** with Microsoft.Extensions.Logging
- **Local AI integration** via Ollama (llama3.2, llama3.1)
- **Clean architecture** with clear separation of concerns

## 📋 Prerequisites

- .NET 8.0 SDK or later
- Ollama installed and running (https://ollama.ai/)
- Windows, Linux, or macOS

## 🔧 Installation

### 1. Clone the repository
```bash
git clone https://github.com/LBTshimakoda/AgenticAI.Ollama.git
cd AgenticAI.Ollama
```

### 2. Install Ollama and pull a model
```bash
# Install Ollama from https://ollama.ai/
# Then pull a model:
ollama pull llama3.2:1b   # Fast, lightweight
# or
ollama pull llama3.1      # Slower, better quality
```

### 3. Configure the application
Edit `appsettings.json`:
```json
{
  "Ollama": {
    "BaseUrl": "http://localhost:11434",
    "DefaultModel": "llama3.2:1b",
    "MaxTokens": 2000,
    "Temperature": 0.7
  }
}
```

### 4. Build and run
```bash
dotnet restore
dotnet build
dotnet run
```

## 💡 Usage Examples

### General Agent Features
```bash
# Mathematics
You: what is 15 * 8 + 10?

# File operations
You: list files in the current directory
You: read the appsettings.json file
```

### Localization Analysis (Fast Mode - Rule-Based)
```bash
# Direct tool access - instant results
/tool xliff_processor validate TestData/sample.xliff
/tool xliff_processor analyze TestData/sample.xliff

# Detects:
# - Missing translations
# - XML/HTML tag mismatches
# - Number inconsistencies
# - Excessive length differences
# - Untranslated segments
```

### Localization Analysis (AI-Powered)
```bash
# With AI quality assessment
/tool xliff_processor analyze TestData/sample.xliff useAI true

# Or through the localization agent
/loc analyze translation quality in my XLIFF file
```

### Commands
- `/loc <request>` - Use specialized localization agent
- `/general <request>` - Use general-purpose agent
- `/tool <tool_name> <params>` - Direct tool access (fastest)
- `/help` - Show help
- `/clear` - Reset conversation history
- `/quit` - Exit application

## 🏗️ Architecture

```
┌─────────────────────────────────────────┐
│         InteractiveConsoleService       │
│              (User Interface)           │
└───────────────┬─────────────────────────┘
                │
        ┌───────┴────────┐
        │                │
┌───────▼──────┐  ┌─────▼──────────┐
│ General Agent│  │Localization    │
│              │  │Agent           │
└───────┬──────┘  └─────┬──────────┘
        │                │
        │         ┌──────▼───────────┐
        │         │  XliffProcessor  │
        │         │  (IAgentTool)    │
        │         └──────────────────┘
        │
┌───────▼──────────────┐
│    ToolManager       │
│  - Calculator        │
│  - FileSystem        │
│  - [Extensible]      │
└──────────────────────┘
```

## 🧪 Testing

Run the included tests:
```bash
dotnet test
```

Test with sample XLIFF files in `TestData/`:
```bash
/tool xliff_processor analyze TestData/sample.xliff
```

## 📊 Performance

| Operation | Mode | Time | Notes |
|-----------|------|------|-------|
| XLIFF Validation | Rule-based | <50ms | XML structure check |
| Quality Analysis | Rule-based only | <100ms | 6 automated checks |
| Quality Analysis | With AI (3 units) | 9-12s | Using llama3.1 |
| Quality Analysis | With AI (3 units) | 3-5s | Using llama3.2:1b |

## 🔮 Future Enhancements

- [ ] Add JSON translation file support
- [ ] Implement Translation Memory (TMX) integration
- [ ] Add batch file processing
- [ ] Create REST API endpoints
- [ ] Add unit and integration tests
- [ ] Implement RAG for translation consistency
- [ ] Support for XLIFF 2.0
- [ ] Web-based UI

## 🛠️ Tech Stack

- **Language**: C# 12
- **Framework**: .NET 8.0
- **AI Integration**: Ollama (Local LLM)
- **Dependency Injection**: Microsoft.Extensions.DependencyInjection
- **Logging**: Microsoft.Extensions.Logging
- **HTTP Client**: Microsoft.Extensions.Http
- **XML Processing**: System.Xml.Linq
- **Pattern Matching**: Regex

## 📝 Project Structure

```
AgenticAI.Ollama/
├── Agents/               # AI agent implementations
│   ├── IAgent.cs
│   ├── Agent.cs
│   ├── ILocalizationAgent.cs
│   └── LocalizationAgent.cs
├── Tools/                # Extensible tool system
│   ├── IAgentTool.cs
│   ├── CalculatorTool.cs
│   ├── FileSystemTool.cs
│   └── Localization/
│       ├── IXliffProcessor.cs
│       └── XliffProcessor.cs
├── Services/             # Core services
│   ├── IOllamaService.cs
│   ├── OllamaService.cs
│   └── InteractiveConsoleService.cs
├── Models/               # Data models
│   └── Localization/
│       ├── TranslationUnit.cs
│       ├── QualityIssue.cs
│       ├── QualityReport.cs
│       └── LocalizationProject.cs
├── Configuration/        # Configuration classes
│   ├── OllamaOptions.cs
│   └── AgentOptions.cs
├── TestData/            # Sample XLIFF files
└── Program.cs           # Application entry point
```

## 🤝 Contributing

This is a demonstration project, but suggestions and feedback are welcome!

## 👨‍💻 Author

**German Kurevlev**
- 20+ years of software development and localization engineering experience
- LinkedIn: https://www.linkedin.com/in/german-kurevlev-13258a37a/
- Email: gkourevlev@hotmail.com

## 📄 License

This project is open source and available under the MIT License.

## 🙏 Acknowledgments

- Built with [Ollama](https://ollama.ai/) for local LLM integration
- Inspired by modern agentic AI architectures
- Developed as a demonstration of localization automation expertise

---

**Note**: This is a portfolio/demonstration project showcasing:
- Modern .NET development practices
- Agentic AI architecture patterns
- Domain-specific tooling (localization)
- Clean code and SOLID principles
