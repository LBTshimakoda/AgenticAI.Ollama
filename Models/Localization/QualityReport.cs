// Models/Localization/QualityReport.cs
namespace AgenticAI.Ollama.Models.Localization
{
    /// <summary>
    /// Comprehensive quality report for analyzed XLIFF file(s)
    /// </summary>
    public class QualityReport
    {
        /// <summary>
        /// Name of the file or project being analyzed
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Total number of translation units in the file
        /// </summary>
        public int TotalUnits { get; set; }

        /// <summary>
        /// Number of units that have been translated
        /// </summary>
        public int TranslatedUnits { get; set; }

        /// <summary>
        /// Number of units that have been approved/finalized
        /// </summary>
        public int ApprovedUnits { get; set; }

        /// <summary>
        /// List of all quality issues found
        /// </summary>
        public List<QualityIssue> Issues { get; set; } = new();

        /// <summary>
        /// Percentage of translation completion (0-100)
        /// </summary>
        public double CompletionPercentage => TotalUnits > 0
            ? (double)TranslatedUnits / TotalUnits * 100
            : 0;

        /// <summary>
        /// Overall quality status based on issues found
        /// </summary>
        public string OverallStatus
        {
            get
            {
                if (Issues.Count == 0)
                    return "Good";

                if (Issues.Any(i => i.Severity.Equals("High", StringComparison.OrdinalIgnoreCase)))
                    return "Critical";

                return "Warning";
            }
        }

        /// <summary>
        /// Returns a formatted summary of the report
        /// </summary>
        public string GetSummary()
        {
            return $"Quality Report: {FileName}\n" +
                   $"Total Units: {TotalUnits}\n" +
                   $"Completion: {CompletionPercentage:F1}%\n" +
                   $"Status: {OverallStatus}\n" +
                   $"Issues: {Issues.Count}";
        }
    }
}