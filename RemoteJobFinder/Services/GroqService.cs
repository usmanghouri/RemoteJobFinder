using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Options;
using RemoteJobFinder.Models;

namespace RemoteJobFinder.Services;

public class AiServiceException : Exception
{
    public int StatusCode { get; }
    public AiServiceException(string message, int statusCode) : base(message) => StatusCode = statusCode;
}

public class GroqService
{
    private readonly HttpClient _http;
    private readonly GroqOptions _options;
    private readonly ILogger<GroqService> _logger;

    public GroqService(HttpClient http, IOptions<GroqOptions> options, ILogger<GroqService> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<string> ChatAsync(
        string systemPrompt, string userPrompt, CancellationToken ct,
        double temperature = 0.6, int maxTokens = 2500)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException("AI API key is not configured.");

        var request = new GroqChatRequest
        {
            Model = _options.Model,
            Temperature = temperature,
            MaxTokens = maxTokens,
            ReasoningEffort = _options.ReasoningEffort,
            Messages = new List<GroqMessage>
            {
                new() { Role = "system", Content = systemPrompt },
                new() { Role = "user", Content = userPrompt }
            }
        };

        try
        {
            using var response = await _http.PostAsJsonAsync("chat/completions", request, ct);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning("AI provider returned {Status}: {Body}", (int)response.StatusCode, body);

                var busy = response.StatusCode == HttpStatusCode.TooManyRequests;
                throw new AiServiceException(
                    busy ? "The AI service is busy right now. Please wait a moment and try again."
                         : "The AI service could not complete the request.",
                    busy ? 429 : 502);
            }

            var result = await response.Content.ReadFromJsonAsync<GroqChatResponse>(ct);
            return result?.Choices.FirstOrDefault()?.Message.Content?.Trim() ?? "";
        }
        catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException or JsonException)
                                   && !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "AI request failed");
            throw new AiServiceException("Could not reach the AI service. Please try again.", 502);
        }
    }
}