using System.Text.Json;
using System.Text.Json.Serialization;

namespace TripWise.Infrastructure.Gemini;

public sealed record GeminiRequest(
    [property: JsonPropertyName("contents")] IReadOnlyList<GeminiContent> Contents,
    [property: JsonPropertyName("generationConfig")] GeminiGenerationConfig? GenerationConfig = null,
    [property: JsonPropertyName("systemInstruction")] GeminiContent? SystemInstruction = null,
    [property: JsonPropertyName("tools")] IReadOnlyList<GeminiTool>? Tools = null);

public sealed record GeminiGenerationConfig(
    [property: JsonPropertyName("responseMimeType")] string? ResponseMimeType = null,
    [property: JsonPropertyName("responseSchema")] object? ResponseSchema = null,
    [property: JsonPropertyName("thinkingConfig")] GeminiThinkingConfig? ThinkingConfig = null,
    [property: JsonPropertyName("maxOutputTokens")] int? MaxOutputTokens = null);

public sealed record GeminiThinkingConfig(
    [property: JsonPropertyName("thinkingLevel")] string ThinkingLevel);

public sealed record GeminiTool(
    [property: JsonPropertyName("functionDeclarations")] IReadOnlyList<GeminiFunctionDeclaration> FunctionDeclarations);

public sealed record GeminiFunctionDeclaration(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("parameters")] object Parameters);

public sealed record GeminiContent(
    [property: JsonPropertyName("role")] string? Role,
    [property: JsonPropertyName("parts")] IReadOnlyList<GeminiPart>? Parts);

public sealed record GeminiPart(
    [property: JsonPropertyName("text")] string? Text = null,
    [property: JsonPropertyName("thought")] bool? Thought = null,
    [property: JsonPropertyName("thoughtSignature")] string? ThoughtSignature = null,
    [property: JsonPropertyName("functionCall")] GeminiFunctionCall? FunctionCall = null,
    [property: JsonPropertyName("functionResponse")] GeminiFunctionResponse? FunctionResponse = null);

public sealed record GeminiFunctionCall(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("args")] Dictionary<string, JsonElement>? Args);

public sealed record GeminiFunctionResponse(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("response")] object Response);

public sealed record GeminiResponse(
    [property: JsonPropertyName("candidates")] IReadOnlyList<GeminiCandidate>? Candidates)
{
    public IReadOnlyList<GeminiPart> Parts => Candidates?.FirstOrDefault()?.Content?.Parts ?? [];

    public string Text => string.Concat(Parts.Where(part => part.Thought != true).Select(part => part.Text));
}

public sealed record GeminiCandidate(
    [property: JsonPropertyName("content")] GeminiContent? Content);
