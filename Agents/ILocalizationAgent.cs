// Agents/ILocalizationAgent.cs
using AgenticAI.Ollama.Models.Localization;

namespace AgenticAI.Ollama.Agents
{
    /// <summary>
    /// Interface for the specialized Localization AI Agent
    /// Handles translation quality analysis, XLIFF processing, and localization workflows
    /// </summary>
    public interface ILocalizationAgent
    {
        /// <summary>
        /// Processes a user's localization-related request using AI and available tools
        /// </summary>
        /// <param name="userRequest">The user's natural language request (e.g., "analyze my XLIFF file")</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>AI-generated response after processing the request and using tools as needed</returns>
        /// <example>
        /// var response = await _localizationAgent.ProcessRequestAsync(
        ///     "Analyze the translation quality in TestData/sample.xliff", 
        ///     cancellationToken);
        /// </example>
        Task<string> ProcessRequestAsync(string userRequest, CancellationToken cancellationToken = default);

        /// <summary>
        /// Analyzes an entire localization project across multiple files
        /// </summary>
        /// <param name="project">Localization project containing file paths and metadata</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Consolidated quality report for all files in the project</returns>
        /// <example>
        /// var project = new LocalizationProject 
        /// {
        ///     Name = "Mobile App Localization",
        ///     FilePaths = new List&lt;string&gt; { "file1.xliff", "file2.xliff" },
        ///     SourceLanguage = "en-US",
        ///     TargetLanguage = "es-ES"
        /// };
        /// var report = await _localizationAgent.AnalyzeProjectAsync(project, cancellationToken);
        /// </example>
        Task<QualityReport> AnalyzeProjectAsync(LocalizationProject project, CancellationToken cancellationToken = default);
    }
}