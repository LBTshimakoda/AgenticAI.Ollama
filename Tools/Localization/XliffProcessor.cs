// Tools/Localization/XliffProcessor.cs
// COMPLETE CORRECTED VERSION

using AgenticAI.Ollama.Models.Localization;
using AgenticAI.Ollama.Services;
using System.Xml.Linq;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace AgenticAI.Ollama.Tools.Localization
{
    public class XliffProcessor : IXliffProcessor
    {
        private readonly IOllamaService _ollamaService;
        private readonly ILogger<XliffProcessor> _logger;

        public string Name => "xliff_processor";
        public string Description => "Process XLIFF files for translation analysis. Parameters: action (parse|analyze|validate), filePath (string), useAI (bool, default false)";

        public XliffProcessor(IOllamaService ollamaService, ILogger<XliffProcessor> logger)
        {
            _ollamaService = ollamaService;
            _logger = logger;
        }

        public async Task<string> ExecuteAsync(Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
        {
            try
            {
                var action = parameters.GetValueOrDefault("action")?.ToString() ?? "analyze";
                var filePath = parameters.GetValueOrDefault("filePath")?.ToString() ?? string.Empty;

                // FIXED: Default to FALSE (fast mode), require explicit opt-in for AI
                var useAI = false;
                if (parameters.ContainsKey("useAI"))
                {
                    var useAIValue = parameters["useAI"]?.ToString()?.ToLower();
                    useAI = useAIValue == "true" || useAIValue == "1" || useAIValue == "yes";
                }

                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                {
                    return "Error: File path is required and file must exist.";
                }

                _logger.LogInformation($"Processing XLIFF: action={action}, useAI={useAI}, file={Path.GetFileName(filePath)}");

                return action.ToLower() switch
                {
                    "parse" => await ParseAndSummarize(filePath),
                    "analyze" => await AnalyzeAndReport(filePath, useAI),
                    "validate" => ValidateAndReport(filePath),
                    _ => "Error: Unknown action. Use 'parse', 'analyze', or 'validate'."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing XLIFF file");
                return $"Error processing XLIFF: {ex.Message}";
            }
        }

        public async Task<List<TranslationUnit>> ParseXliffAsync(string filePath)
        {
            var units = new List<TranslationUnit>();

            try
            {
                var doc = XDocument.Load(filePath);
                var xliffNamespace = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;

                var transUnits = doc.Descendants(xliffNamespace + "trans-unit");

                foreach (var unit in transUnits)
                {
                    var translationUnit = new TranslationUnit
                    {
                        Id = unit.Attribute("id")?.Value ?? string.Empty,
                        Source = unit.Element(xliffNamespace + "source")?.Value ?? string.Empty,
                        Target = unit.Element(xliffNamespace + "target")?.Value ?? string.Empty,
                        State = unit.Element(xliffNamespace + "target")?.Attribute("state")?.Value ?? string.Empty,
                        Note = unit.Element(xliffNamespace + "note")?.Value ?? string.Empty
                    };

                    units.Add(translationUnit);
                }

                _logger.LogInformation($"Parsed {units.Count} translation units from {Path.GetFileName(filePath)}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error parsing XLIFF file: {filePath}");
                throw;
            }

            return units;
        }

        public async Task<QualityReport> AnalyzeQualityAsync(string filePath, bool useAI = false)
        {
            var units = await ParseXliffAsync(filePath);
            var report = new QualityReport
            {
                FileName = Path.GetFileName(filePath),
                TotalUnits = units.Count,
                TranslatedUnits = units.Count(u => u.IsTranslated),
                ApprovedUnits = units.Count(u => u.IsApproved)
            };

            _logger.LogInformation("Running rule-based quality checks...");

            foreach (var unit in units)
            {
                // Check 1: Missing translation
                if (string.IsNullOrEmpty(unit.Target) && !string.IsNullOrEmpty(unit.Source))
                {
                    report.Issues.Add(new QualityIssue
                    {
                        Type = "Missing Translation",
                        Description = "Source text exists but target is empty",
                        Severity = "High",
                        TranslationUnitId = unit.Id
                    });
                }

                // Check 2: Tag mismatch
                if (HasTagMismatch(unit.Source, unit.Target))
                {
                    report.Issues.Add(new QualityIssue
                    {
                        Type = "Tag Mismatch",
                        Description = "XML/HTML tags don't match between source and target",
                        Severity = "High",
                        TranslationUnitId = unit.Id
                    });
                }

                // Check 3: Number mismatch
                var numberIssue = CheckNumberMismatch(unit);
                if (numberIssue != null)
                {
                    report.Issues.Add(numberIssue);
                }

                // Check 4: Excessive length difference
                var lengthIssue = CheckLengthDiscrepancy(unit);
                if (lengthIssue != null)
                {
                    report.Issues.Add(lengthIssue);
                }

                // Check 5: Untranslated text (source == target)
                if (unit.IsTranslated && IsLikelyUntranslated(unit))
                {
                    report.Issues.Add(new QualityIssue
                    {
                        Type = "Untranslated Text",
                        Description = "Target appears to be identical or very similar to source",
                        Severity = "Medium",
                        TranslationUnitId = unit.Id
                    });
                }

                // Check 6: Leading/trailing whitespace mismatch
                var whitespaceIssue = CheckWhitespaceMismatch(unit);
                if (whitespaceIssue != null)
                {
                    report.Issues.Add(whitespaceIssue);
                }
            }

            _logger.LogInformation($"Rule-based checks complete. Found {report.Issues.Count} issues.");

            // Optional AI analysis
            if (useAI)
            {
                _logger.LogInformation("Running AI-powered subjective quality analysis...");
                _logger.LogWarning("Note: AI suggestions should be validated by human reviewers");

                var translatedUnits = units.Where(u => u.IsTranslated).ToList();
                int processedCount = 0;

                foreach (var unit in translatedUnits)
                {
                    processedCount++;
                    _logger.LogInformation($"AI analyzing unit {processedCount}/{translatedUnits.Count}: {unit.Id}");

                    var aiIssues = await AnalyzeTranslationQualityWithAI(unit);

                    // Mark AI issues as suggestions
                    foreach (var issue in aiIssues)
                    {
                        issue.Description = $"[AI Suggestion] {issue.Description} - Requires human validation";
                    }

                    report.Issues.AddRange(aiIssues);
                }

                _logger.LogInformation($"AI analysis complete. Total issues: {report.Issues.Count}");
            }
            else
            {
                _logger.LogInformation("AI analysis skipped (useAI=false). Only rule-based checks performed.");
            }

            return report;
        }

        public bool ValidateXliffStructure(string filePath)
        {
            try
            {
                var doc = XDocument.Load(filePath);

                if (doc.Root?.Name.LocalName != "xliff")
                {
                    _logger.LogWarning($"Invalid XLIFF: Root element is not 'xliff'");
                    return false;
                }

                var files = doc.Descendants().Where(e => e.Name.LocalName == "file");
                if (!files.Any())
                {
                    _logger.LogWarning($"Invalid XLIFF: No file elements found");
                    return false;
                }

                _logger.LogInformation($"XLIFF structure validation passed for {Path.GetFileName(filePath)}");
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"XLIFF validation failed: {filePath}");
                return false;
            }
        }

        private async Task<string> ParseAndSummarize(string filePath)
        {
            var units = await ParseXliffAsync(filePath);
            return $"Parsed XLIFF file '{Path.GetFileName(filePath)}': {units.Count} translation units found. " +
                   $"Translated: {units.Count(u => u.IsTranslated)}, Approved: {units.Count(u => u.IsApproved)}";
        }

        private async Task<string> AnalyzeAndReport(string filePath, bool useAI)
        {
            var startTime = DateTime.UtcNow;
            var report = await AnalyzeQualityAsync(filePath, useAI);
            var duration = DateTime.UtcNow - startTime;

            var summary = $"Quality Analysis for '{report.FileName}' ({duration.TotalSeconds:F1}s):\n" +
                         $"- Total Units: {report.TotalUnits}\n" +
                         $"- Completion: {report.CompletionPercentage:F1}%\n" +
                         $"- Status: {report.OverallStatus}\n" +
                         $"- Issues Found: {report.Issues.Count}\n" +
                         $"- AI Analysis: {(useAI ? "Enabled" : "Disabled")}";

            if (report.Issues.Any())
            {
                summary += "\n\nIssues Found:\n";
                summary += string.Join("\n", report.Issues.Select(i =>
                    $"- [{i.TranslationUnitId}] {i.Type} ({i.Severity}): {i.Description}"));
            }

            return summary;
        }

        private string ValidateAndReport(string filePath)
        {
            var isValid = ValidateXliffStructure(filePath);
            return $"XLIFF Validation for '{Path.GetFileName(filePath)}': {(isValid ? "PASSED" : "FAILED")}";
        }

        private bool HasTagMismatch(string source, string target)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(target))
                return false;

            var tagPattern = @"<[^>]+>";
            var sourceTags = Regex.Matches(source, tagPattern).Select(m => m.Value).OrderBy(t => t).ToList();
            var targetTags = Regex.Matches(target, tagPattern).Select(m => m.Value).OrderBy(t => t).ToList();

            return !sourceTags.SequenceEqual(targetTags);
        }

        private QualityIssue? CheckNumberMismatch(TranslationUnit unit)
        {
            if (!unit.IsTranslated) return null;

            var sourceNumbers = ExtractNumbers(unit.Source);
            var targetNumbers = ExtractNumbers(unit.Target);

            if (sourceNumbers.Count != targetNumbers.Count)
            {
                return new QualityIssue
                {
                    Type = "Number Count Mismatch",
                    Description = $"Source has {sourceNumbers.Count} number(s), target has {targetNumbers.Count}",
                    Severity = "High",
                    TranslationUnitId = unit.Id
                };
            }

            var sourceSorted = sourceNumbers.OrderBy(n => n).ToList();
            var targetSorted = targetNumbers.OrderBy(n => n).ToList();

            if (!sourceSorted.SequenceEqual(targetSorted))
            {
                return new QualityIssue
                {
                    Type = "Number Value Mismatch",
                    Description = $"Numbers differ: Source [{string.Join(", ", sourceNumbers)}] vs Target [{string.Join(", ", targetNumbers)}]",
                    Severity = "High",
                    TranslationUnitId = unit.Id
                };
            }

            return null;
        }

        private List<string> ExtractNumbers(string text)
        {
            if (string.IsNullOrEmpty(text)) return new List<string>();

            var pattern = @"\d+(?:[.,]\d+)?%?";
            return Regex.Matches(text, pattern)
                .Cast<Match>()
                .Select(m => m.Value)
                .ToList();
        }

        private QualityIssue? CheckLengthDiscrepancy(TranslationUnit unit)
        {
            if (!unit.IsTranslated) return null;
            if (unit.Source.Length < 10) return null;

            var sourceLen = unit.Source.Length;
            var targetLen = unit.Target.Length;
            var ratio = (double)targetLen / sourceLen;

            if (ratio > 3.0 || ratio < 0.3)
            {
                var percentage = Math.Abs((ratio - 1) * 100);
                return new QualityIssue
                {
                    Type = "Excessive Length Difference",
                    Description = $"Target length is {ratio:F1}x source length ({percentage:F0}% difference)",
                    Severity = "Medium",
                    TranslationUnitId = unit.Id
                };
            }

            return null;
        }

        private bool IsLikelyUntranslated(TranslationUnit unit)
        {
            if (string.IsNullOrEmpty(unit.Source) || string.IsNullOrEmpty(unit.Target))
                return false;

            if (unit.Source.Equals(unit.Target, StringComparison.OrdinalIgnoreCase))
                return true;

            var similarity = CalculateSimilarity(unit.Source, unit.Target);
            return similarity > 0.9;
        }

        private double CalculateSimilarity(string s1, string s2)
        {
            var len = Math.Max(s1.Length, s2.Length);
            if (len == 0) return 1.0;

            var matches = 0;
            var minLen = Math.Min(s1.Length, s2.Length);

            for (int i = 0; i < minLen; i++)
            {
                if (char.ToLower(s1[i]) == char.ToLower(s2[i]))
                    matches++;
            }

            return (double)matches / len;
        }

        private QualityIssue? CheckWhitespaceMismatch(TranslationUnit unit)
        {
            if (!unit.IsTranslated) return null;

            var sourceLeading = unit.Source.TakeWhile(char.IsWhiteSpace).Count();
            var sourceTrailing = unit.Source.Reverse().TakeWhile(char.IsWhiteSpace).Count();

            var targetLeading = unit.Target.TakeWhile(char.IsWhiteSpace).Count();
            var targetTrailing = unit.Target.Reverse().TakeWhile(char.IsWhiteSpace).Count();

            if (sourceLeading != targetLeading || sourceTrailing != targetTrailing)
            {
                return new QualityIssue
                {
                    Type = "Whitespace Mismatch",
                    Description = "Leading or trailing whitespace doesn't match between source and target",
                    Severity = "Low",
                    TranslationUnitId = unit.Id
                };
            }

            return null;
        }

        private async Task<List<QualityIssue>> AnalyzeTranslationQualityWithAI(TranslationUnit unit)
        {
            var issues = new List<QualityIssue>();

            try
            {
                var prompt = $@"You are a professional translation quality reviewer. Analyze this translation and report ONLY critical errors.

Source: {unit.Source}
Target: {unit.Target}

Report ONLY if you find these CRITICAL issues:
1. Completely wrong meaning (opposite or completely different)
2. Untranslated technical terms that should be translated
3. Severe grammar errors that prevent understanding

DO NOT report:
- Stylistic preferences or minor phrasing differences
- Acceptable paraphrasing or word order changes
- Minor grammar variations that don't affect clarity

If the translation is professionally acceptable, respond exactly: NO ISSUES

If there is a critical error:
ISSUE: [Type] - [Specific problem]

Be strict: Only flag errors a professional translator would consider unacceptable.";

                var response = await _ollamaService.GenerateAsync(prompt);

                if (response.Trim().Equals("NO ISSUES", StringComparison.OrdinalIgnoreCase) ||
                    response.Contains("NO ISSUES", StringComparison.OrdinalIgnoreCase))
                {
                    return issues;
                }

                var lines = response.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                foreach (var line in lines)
                {
                    if (line.Trim().StartsWith("ISSUE:", StringComparison.OrdinalIgnoreCase))
                    {
                        var issuePart = line.Substring(line.IndexOf(':') + 1).Trim();
                        var parts = issuePart.Split(new[] { " - " }, 2, StringSplitOptions.None);

                        if (parts.Length >= 1)
                        {
                            issues.Add(new QualityIssue
                            {
                                Type = parts.Length >= 2 ? parts[0].Trim() : "Quality Issue",
                                Description = parts.Length >= 2 ? parts[1].Trim() : parts[0].Trim(),
                                Severity = "Medium",
                                TranslationUnitId = unit.Id
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"AI analysis failed for unit {unit.Id}");
            }

            return issues;
        }
    }
}