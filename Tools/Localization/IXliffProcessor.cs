// Tools/Localization/IXliffProcessor.cs
using AgenticAI.Ollama.Models.Localization;
using AgenticAI.Ollama.Tools;

namespace AgenticAI.Ollama.Tools.Localization
{
    /// <summary>
    /// Interface for XLIFF file processing and quality analysis
    /// </summary>
    public interface IXliffProcessor : IAgentTool
    {
        /// <summary>
        /// Parses an XLIFF file and extracts all translation units
        /// </summary>
        /// <param name="filePath">Path to the XLIFF file</param>
        /// <returns>List of translation units found in the file</returns>
        Task<List<TranslationUnit>> ParseXliffAsync(string filePath);

        /// <summary>
        /// Analyzes XLIFF file for quality issues
        /// </summary>
        /// <param name="filePath">Path to the XLIFF file</param>
        /// <param name="useAI">Whether to use AI-powered quality analysis (default: true)</param>
        /// <returns>Quality report with all detected issues</returns>
        Task<QualityReport> AnalyzeQualityAsync(string filePath, bool useAI = true);

        /// <summary>
        /// Validates the structure and format of an XLIFF file
        /// </summary>
        /// <param name="filePath">Path to the XLIFF file</param>
        /// <returns>True if the XLIFF structure is valid, false otherwise</returns>
        bool ValidateXliffStructure(string filePath);
    }
}
