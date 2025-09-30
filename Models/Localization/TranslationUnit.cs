using AgenticAI.Ollama.Models.Localization;
using AgenticAI.Ollama.Services;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

// Models/Localization/TranslationUnit.cs
using System.Xml.Linq;

// Models/Localization/TranslationUnit.cs
namespace AgenticAI.Ollama.Models.Localization
{
    /// <summary>
    /// Represents a single translation unit from an XLIFF file
    /// </summary>
    public class TranslationUnit
    {
        /// <summary>
        /// Unique identifier for the translation unit
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// Source text (original language)
        /// </summary>
        public string Source { get; set; } = string.Empty;

        /// <summary>
        /// Target text (translated language)
        /// </summary>
        public string Target { get; set; } = string.Empty;

        /// <summary>
        /// Translation state (e.g., "new", "translated", "final", "signed-off")
        /// </summary>
        public string State { get; set; } = string.Empty;

        /// <summary>
        /// Optional notes or comments for translators
        /// </summary>
        public string Note { get; set; } = string.Empty;

        /// <summary>
        /// Indicates whether this unit has been translated (target is not empty)
        /// </summary>
        public bool IsTranslated => !string.IsNullOrEmpty(Target);

        /// <summary>
        /// Indicates whether this translation has been approved/finalized
        /// </summary>
        public bool IsApproved => State.Equals("final", StringComparison.OrdinalIgnoreCase) ||
                                 State.Equals("signed-off", StringComparison.OrdinalIgnoreCase);
    }
}