// Models/Localization/QualityIssue.cs
namespace AgenticAI.Ollama.Models.Localization
{
    /// <summary>
    /// Represents a quality issue found during translation analysis
    /// </summary>
    public class QualityIssue
    {
        /// <summary>
        /// Type of issue (e.g., "Missing Translation", "Tag Mismatch", "Grammar")
        /// </summary>
        public string Type { get; set; } = string.Empty;

        /// <summary>
        /// Detailed description of the issue
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Severity level: "High", "Medium", or "Low"
        /// </summary>
        public string Severity { get; set; } = string.Empty;

        /// <summary>
        /// ID of the translation unit where this issue was found
        /// </summary>
        public string TranslationUnitId { get; set; } = string.Empty;
    }
}