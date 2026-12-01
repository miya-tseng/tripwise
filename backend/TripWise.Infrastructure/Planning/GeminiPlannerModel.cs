using Microsoft.Extensions.Options;
using TripWise.Application.Planning;
using TripWise.Infrastructure.Gemini;
using TripWise.Infrastructure.Suggestions;

namespace TripWise.Infrastructure.Planning;

public class GeminiPlannerModel(GeminiClient client, IOptions<GeminiOptions> options) : IPlannerModel
{
    public async Task<PlannerModelTurn> NextAsync(PlannerPrompt prompt, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var body = new GeminiRequest(
            prompt.Messages.Select(ToContent).ToList(),
            new GeminiGenerationConfig(
                ThinkingConfig: GeminiClient.ThinkingConfigFor(settings),
                MaxOutputTokens: settings.PlannerMaxOutputTokens),
            new GeminiContent(null, [new GeminiPart(prompt.Instructions)]),
            [new GeminiTool(prompt.Tools.Select(ToDeclaration).ToList())]);

        var response = await client.GenerateAsync(
            body,
            settings.PlannerModels(),
            candidate => candidate.Parts.Any(part => part.FunctionCall is not null) || !string.IsNullOrWhiteSpace(candidate.Text),
            cancellationToken)
            ?? throw new PlannerUnavailableException();

        var calls = response.Parts
            .Where(part => part.FunctionCall is not null)
            .Select((part, index) => new PlannerToolCall(
                $"call-{index + 1}",
                part.FunctionCall!.Name,
                part.FunctionCall.Args ?? [],
                part.ThoughtSignature))
            .ToList();

        return new PlannerModelTurn(response.Text, calls);
    }

    private static GeminiContent ToContent(PlannerMessage message) => message switch
    {
        UserMessage user => new GeminiContent("user", [new GeminiPart(user.Text)]),
        ModelMessage model => new GeminiContent("model", [new GeminiPart(model.Text)]),
        ModelToolCalls toolCalls => new GeminiContent("model", toolCalls.Calls
            .Select(call => new GeminiPart(
                ThoughtSignature: call.Signature,
                FunctionCall: new GeminiFunctionCall(call.Name, new(call.Arguments))))
            .ToList()),
        ToolResults results => new GeminiContent("user", results.Results
            .Select(result => new GeminiPart(FunctionResponse: new GeminiFunctionResponse(
                result.Name,
                new { ok = result.Succeeded, result = result.Message })))
            .ToList()),
        _ => throw new ArgumentOutOfRangeException(nameof(message)),
    };

    private static GeminiFunctionDeclaration ToDeclaration(PlannerTool tool) => new(
        tool.Name,
        tool.Description,
        new
        {
            type = "OBJECT",
            properties = tool.Parameters.ToDictionary(
                parameter => parameter.Name,
                parameter => (object)new
                {
                    type = parameter.Type == PlannerParameterType.Number ? "NUMBER" : "STRING",
                    description = parameter.Description,
                    @enum = parameter.Values,
                }),
            required = tool.Parameters.Where(parameter => parameter.Required).Select(parameter => parameter.Name).ToArray(),
        });
}
