// Models/Localization/LocalizationProject.cs
namespace AgenticAI.Ollama.Models.Localization
{
    /// <summary>
    /// Represents a localization project containing multiple files
    /// </summary>
    public class LocalizationProject
    {
        /// <summary>
        /// Name of the localization project
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// List of file paths to be analyzed in this project
        /// </summary>
        public List<string> FilePaths { get; set; } = new();

        /// <summary>
        /// Source language code (e.g., "en-US", "en-GB")
        /// </summary>
        public string SourceLanguage { get; set; } = string.Empty;

        /// <summary>
        /// Target language code (e.g., "es-ES", "fr-FR", "de-DE")
        /// </summary>
        public string TargetLanguage { get; set; } = string.Empty;

        /// <summary>
        /// Date when the project was created
        /// </summary>
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Optional project description or notes
        /// </summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Gets the number of files in the project
        /// </summary>
        public int FileCount => FilePaths.Count;
    }
}