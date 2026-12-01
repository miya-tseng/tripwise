using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TripWise.Infrastructure.Suggestions;

namespace TripWise.Infrastructure.Gemini;

public class GeminiClient(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    ILogger<GeminiClient> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static GeminiThinkingConfig? ThinkingConfigFor(GeminiOptions settings) =>
        string.IsNullOrWhiteSpace(settings.ThinkingLevel) ? null : new GeminiThinkingConfig(settings.ThinkingLevel);

    public async Task<GeminiResponse?> GenerateAsync(
        GeminiRequest body,
        IEnumerable<string> models,
        Func<GeminiResponse, bool> isUsable,
        CancellationToken cancellationToken = default)
    {
        foreach (var model in models.Distinct())
        {
            var (response, canTryNextModel) = await TryModelAsync(model, body, isUsable, cancellationToken);

            if (response is not null)
            {
                return response;
            }

            if (!canTryNextModel)
            {
                break;
            }
        }

        return null;
    }

    private async Task<(GeminiResponse? Response, bool CanTryNextModel)> TryModelAsync(
        string model,
        GeminiRequest body,
        Func<GeminiResponse, bool> isUsable,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await SendWithRetryAsync(model, body, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini {Model} returned {StatusCode}", model, (int)response.StatusCode);
                return (null, CanFallBackFrom(response.StatusCode));
            }

            var content = await response.Content.ReadFromJsonAsync<GeminiResponse>(JsonOptions, cancellationToken);

            if (content is null || !isUsable(content))
            {
                logger.LogWarning("Gemini {Model} returned no content", model);
                return (null, true);
            }

            return (content, false);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            logger.LogWarning(exception, "Gemini {Model} could not be reached", model);
            return (null, true);
        }
    }

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        string model,
        GeminiRequest body,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;

        for (var attempt = 1; ; attempt++)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"models/{Uri.EscapeDataString(model)}:generateContent")
            {
                Content = JsonContent.Create(body, options: JsonOptions),
            };
            request.Headers.Add("x-goog-api-key", settings.ApiKey);

            var response = await httpClient.SendAsync(request, cancellationToken);

            if (!IsTransient(response.StatusCode) || attempt > settings.MaxRetries)
            {
                return response;
            }

            logger.LogWarning("Gemini {Model} returned {StatusCode}, retrying (attempt {Attempt})", model, (int)response.StatusCode, attempt);
            response.Dispose();
            await Task.Delay(settings.RetryDelay * attempt, cancellationToken);
        }
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable;

    private static bool CanFallBackFrom(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.NotFound or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests
        || (int)statusCode >= 500;
}
