using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

namespace AgenticAI.Ollama.Tools;

public class FileSystemTool : IAgentTool
{
    private readonly ILogger<FileSystemTool> _logger;
    private readonly HashSet<string> _allowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".json", ".xml", ".csv", ".log", ".md", ".yml", ".yaml", ".config"
    };

    public FileSystemTool(ILogger<FileSystemTool> logger)
    {
        _logger = logger;
    }

    public string Name => "filesystem";

    public string Description =>
        "Read files or list directory contents. " +
        "Parameters: 'path' (string) - file or directory path, 'action' (string) - 'read' or 'list'. " +
        "Only reads safe text files (txt, json, xml, csv, log, md, yml, config).";

    public async Task<string> ExecuteAsync(Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("FileSystem tool called with parameters: {Parameters}",
            string.Join(", ", parameters.Select(p => $"{p.Key}={p.Value}")));

        if (!parameters.TryGetValue("path", out var pathObj) ||
            !parameters.TryGetValue("action", out var actionObj))
        {
            return ToolResult.Error("Missing required parameters. Need 'path' and 'action'").Content;
        }

        var path = pathObj.ToString()?.Trim();
        var action = actionObj.ToString()?.Trim().ToLower();

        if (string.IsNullOrWhiteSpace(path))
        {
            return ToolResult.Error("Path cannot be empty").Content;
        }

        if (action != "read" && action != "list")
        {
            return ToolResult.Error("Action must be 'read' or 'list'").Content;
        }

        try
        {
            // Security check - prevent path traversal attacks
            var fullPath = Path.GetFullPath(path);
            var currentDir = Directory.GetCurrentDirectory();

            if (!fullPath.StartsWith(currentDir, StringComparison.OrdinalIgnoreCase))
            {
                return ToolResult.Error("Access denied: Cannot access files outside current directory").Content;
            }

            switch (action)
            {
                case "read":
                    return await ReadFileAsync(fullPath, cancellationToken);

                case "list":
                    return ListDirectory(fullPath);

                default:
                    return ToolResult.Error($"Unknown action: {action}").Content;
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Access denied for path: {Path}", path);
            return ToolResult.Error($"Access denied: {ex.Message}").Content;
        }
        catch (DirectoryNotFoundException ex)
        {
            _logger.LogWarning(ex, "Directory not found: {Path}", path);
            return ToolResult.Error($"Directory not found: {path}").Content;
        }
        catch (FileNotFoundException ex)
        {
            _logger.LogWarning(ex, "File not found: {Path}", path);
            return ToolResult.Error($"File not found: {path}").Content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error accessing filesystem path: {Path}", path);
            return ToolResult.Error($"Filesystem error: {ex.Message}").Content;
        }
    }

    private async Task<string> ReadFileAsync(string filePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(filePath))
        {
            return ToolResult.Error($"File does not exist: {filePath}").Content;
        }

        var extension = Path.GetExtension(filePath);
        if (!_allowedExtensions.Contains(extension))
        {
            return ToolResult.Error($"File type not allowed: {extension}. Allowed types: {string.Join(", ", _allowedExtensions)}").Content;
        }

        // Check file size (limit to 1MB)
        var fileInfo = new FileInfo(filePath);
        if (fileInfo.Length > 1024 * 1024)
        {
            return ToolResult.Error("File too large. Maximum size: 1MB").Content;
        }

        _logger.LogDebug("Reading file: {FilePath}", filePath);
        var content = await File.ReadAllTextAsync(filePath, cancellationToken);

        // Truncate very long content
        if (content.Length > 10000)
        {
            content = content[..10000] + "\n\n... [Content truncated - file is longer]";
        }

        return ToolResult.Success($"File content of '{Path.GetFileName(filePath)}':\n\n{content}").Content;
    }

    private string ListDirectory(string dirPath)
    {
        if (!Directory.Exists(dirPath))
        {
            return ToolResult.Error($"Directory does not exist: {dirPath}").Content;
        }

        _logger.LogDebug("Listing directory: {DirPath}", dirPath);

        var entries = new List<string>();

        // Get directories
        var directories = Directory.GetDirectories(dirPath)
            .Select(d => $"📁 {Path.GetFileName(d)}/")
            .OrderBy(d => d);
        entries.AddRange(directories);

        // Get files with size info
        var files = Directory.GetFiles(dirPath)
            .Select(f =>
            {
                var fileInfo = new FileInfo(f);
                var size = FormatFileSize(fileInfo.Length);
                return $"📄 {Path.GetFileName(f)} ({size})";
            })
            .OrderBy(f => f);
        entries.AddRange(files);

        if (!entries.Any())
        {
            return ToolResult.Success($"Directory '{Path.GetFileName(dirPath)}' is empty").Content;
        }

        var result = $"Contents of directory '{Path.GetFileName(dirPath)}':\n\n" +
                    string.Join("\n", entries);

        return ToolResult.Success(result).Content;
    }

    private static string FormatFileSize(long bytes)
    {
        string[] suffixes = { "B", "KB", "MB", "GB" };
        int counter = 0;
        decimal number = bytes;

        while (Math.Round(number / 1024) >= 1)
        {
            number /= 1024;
            counter++;
        }

        return $"{number:n1}{suffixes[counter]}";
    }
}