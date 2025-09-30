using AgenticAI.Ollama.Cofiguration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AgenticAI.Ollama.Services;

public class OllamaService : IOllamaService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public OllamaService(
        HttpClient httpClient,
        IOptions<OllamaOptions> options,
        ILogger<OllamaService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;

        // Configure HttpClient
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);

        // Configure JSON serialization (snake_case for Ollama API)
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = false
        };
    }

    public async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Checking Ollama health");
            var response = await _httpClient.GetAsync("/api/version", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ollama health check failed");
            return false;
        }
    }

    public async Task<string> GenerateAsync(string prompt, string? model = null, CancellationToken cancellationToken = default)
    {
        var request = new OllamaGenerateRequest
        {
            Model = model ?? _options.DefaultModel,
            Prompt = prompt,
            Stream = false,
            Options = new OllamaRequestOptions
            {
                Temperature = _options.Temperature,
                NumPredict = _options.MaxTokens
            }
        };

        _logger.LogInformation("Sending generate request to Ollama. Model: {Model}, Prompt length: {Length}",
            request.Model, prompt.Length);

        try
        {
            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/generate", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<OllamaGenerateResponse>(responseJson, _jsonOptions);

            _logger.LogDebug("Received response from Ollama. Length: {Length}", result?.Response?.Length ?? 0);
            return result?.Response ?? string.Empty;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while calling Ollama API");
            throw new InvalidOperationException($"Failed to communicate with Ollama: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout while calling Ollama API");
            throw new TimeoutException("Ollama request timed out", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Ollama response");
            throw new InvalidOperationException("Invalid response from Ollama", ex);
        }
    }

    public async Task<string> ChatAsync(List<ChatMessage> messages, string? model = null, CancellationToken cancellationToken = default)
    {
        var request = new OllamaChatRequest
        {
            Model = model ?? _options.DefaultModel,
            Messages = messages,
            Stream = false,
            Options = new OllamaRequestOptions
            {
                Temperature = _options.Temperature,
                NumPredict = _options.MaxTokens
            }
        };

        _logger.LogInformation("Sending chat request to Ollama. Model: {Model}, Messages: {Count}",
            request.Model, messages.Count);

        try
        {
            var json = JsonSerializer.Serialize(request, _jsonOptions);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync("/api/chat", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<OllamaChatResponse>(responseJson, _jsonOptions);

            _logger.LogDebug("Received chat response from Ollama. Length: {Length}",
                result?.Message?.Content?.Length ?? 0);
            return result?.Message?.Content ?? string.Empty;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error while calling Ollama chat API");
            throw new InvalidOperationException($"Failed to communicate with Ollama: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogError(ex, "Timeout while calling Ollama chat API");
            throw new TimeoutException("Ollama chat request timed out", ex);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Ollama chat response");
            throw new InvalidOperationException("Invalid response from Ollama chat", ex);
        }
    }
}