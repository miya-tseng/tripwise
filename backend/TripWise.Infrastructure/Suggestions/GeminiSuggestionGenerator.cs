using Microsoft.Extensions.Options;
using TripWise.Application.Suggestions;
using TripWise.Infrastructure.Gemini;

namespace TripWise.Infrastructure.Suggestions;

public class GeminiSuggestionGenerator(GeminiClient client, IOptions<GeminiOptions> options) : ISuggestionGenerator
{
    private static readonly object ResponseSchema = new
    {
        type = "OBJECT",
        properties = new
        {
            suggestions = new
            {
                type = "ARRAY",
                items = new
                {
                    type = "OBJECT",
                    properties = new
                    {
                        name = new { type = "STRING" },
                        area = new { type = "STRING" },
                        reason = new { type = "STRING" },
                        suggestedMinutes = new { type = "INTEGER" },
                    },
                    required = new[] { "name", "area", "reason", "suggestedMinutes" },
                },
            },
        },
        required = new[] { "suggestions" },
    };

    public async Task<IReadOnlyList<SuggestionIdea>> GenerateAsync(
        SuggestionContext context,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var body = new GeminiRequest(
            [new GeminiContent("user", [new GeminiPart(SuggestionPrompt.Build(context))])],
            new GeminiGenerationConfig("application/json", ResponseSchema, GeminiClient.ThinkingConfigFor(settings)));

        var response = await client.GenerateAsync(
            body,
            settings.FallbackModels.Prepend(settings.Model),
            candidate => !string.IsNullOrWhiteSpace(candidate.Text),
            cancellationToken);
        var json = response?.Text;

        if (string.IsNullOrWhiteSpace(json))
        {
            throw new SuggestionsUnavailableException();
        }

        return SuggestionIdeaParser.Parse(json);
    }
}
