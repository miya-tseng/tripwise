using System.Text.Json;
using TripWise.Application.Dtos;

namespace TripWise.Application.Planning;

public abstract record PlannerMessage;

public sealed record UserMessage(string Text) : PlannerMessage;

public sealed record ModelMessage(string Text) : PlannerMessage;

public sealed record ModelToolCalls(IReadOnlyList<PlannerToolCall> Calls) : PlannerMessage;

public sealed record ToolResults(IReadOnlyList<PlannerToolResult> Results) : PlannerMessage;

public sealed record PlannerToolCall(
    string Id,
    string Name,
    IReadOnlyDictionary<string, JsonElement> Arguments,
    string? Signature = null);

public sealed record PlannerToolResult(string CallId, string Name, bool Succeeded, string Message);

public sealed record PlannerModelTurn(string? Text, IReadOnlyList<PlannerToolCall> ToolCalls)
{
    public static PlannerModelTurn Reply(string text) => new(text, []);

    public static PlannerModelTurn Call(params PlannerToolCall[] calls) => new(null, calls);
}

public sealed record PlannerPrompt(
    string Instructions,
    IReadOnlyList<PlannerMessage> Messages,
    IReadOnlyList<PlannerTool> Tools,
    PlannerSnapshot? Snapshot,
    PlannerPage Page = PlannerPage.Itinerary);
