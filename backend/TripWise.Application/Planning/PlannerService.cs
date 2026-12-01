using TripWise.Application.Currencies;
using TripWise.Application.Dtos;
using TripWise.Application.Mappings;
using TripWise.Application.Services;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public class PlannerService(
    ITripRepository repository,
    IExchangeRateProvider exchangeRateProvider,
    IPlannerModel model,
    PlannerTools tools,
    PlannerTravel travel,
    PlaceResolver placeResolver,
    IPlannerPageContext pageContext,
    PlannerBudget budget,
    TimeProvider timeProvider)
{
    public const int MaxMessageLength = 2000;
    public const int MaxHistoryMessages = 30;
    public const int MaxModelCalls = 8;

    public async Task<PlanReplyDto> PlanAsync(Guid tripId, PlanRequestDto request, CancellationToken cancellationToken = default)
    {
        var message = Validate(request);
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);

        var context = await pageContext.DescribeAsync(request.Page ?? PlannerPage.Itinerary, tripId, cancellationToken);

        return await RunAsync(PlannerSession.ForTrip(trip, request.Changes), request, message, context, cancellationToken);
    }

    public async Task<PlanReplyDto> PlanNewTripAsync(PlanRequestDto request, CancellationToken cancellationToken = default)
    {
        var message = Validate(request);

        var context = await pageContext.DescribeAsync(request.Page ?? PlannerPage.Home, null, cancellationToken);

        return await RunAsync(PlannerSession.ForNewTrip(request.Trip, request.Changes), request, message, context, cancellationToken);
    }

    public async Task ApplyAsync(Guid tripId, ApplyPlanDto plan, CancellationToken cancellationToken = default)
    {
        if (plan.Changes.Count == 0)
        {
            throw new DomainException("There are no changes to apply.", ErrorCodes.NoChangesToApply);
        }

        ValidateCount(plan.Changes);
        var trip = await repository.GetRequiredAsync(tripId, cancellationToken);

        await ApplyChangesAsync(trip, plan.Changes, cancellationToken);
        await repository.UpdateAsync(trip, cancellationToken);
    }

    public async Task<TripDto> ApplyNewTripAsync(ApplyNewTripPlanDto plan, CancellationToken cancellationToken = default)
    {
        var proposed = plan.Trip ?? throw new DomainException("There is no trip to create.", ErrorCodes.NoTripToCreate);
        ValidateCount(plan.Changes);

        var destination = await placeResolver.ResolveAsync(proposed.Destination?.PlaceId, null, null, cancellationToken);
        var trip = Trip.Create(proposed.Name, proposed.StartDate, proposed.EndDate, destination);

        await ApplyChangesAsync(trip, plan.Changes, cancellationToken);
        await repository.AddAsync(trip, cancellationToken);

        return trip.ToDto();
    }

    private async Task<PlanReplyDto> RunAsync(
        PlannerSession session,
        PlanRequestDto request,
        string message,
        string context,
        CancellationToken cancellationToken)
    {
        var page = request.Page ?? (session.IsNewTrip ? PlannerPage.Home : PlannerPage.Itinerary);
        var rates = await exchangeRateProvider.GetLatestAsync(cancellationToken);
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var language = PlannerLanguage.Of(message, request.Locale);
        var messages = request.History
            .Select<PlannerMessageDto, PlannerMessage>(item => item.Role == PlannerRole.User
                ? new UserMessage(item.Text)
                : new ModelMessage(item.Text))
            .Append(new UserMessage(message))
            .ToList();

        for (var call = 0; call < MaxModelCalls; call++)
        {
            if (!budget.TryUse())
            {
                if (call == 0)
                {
                    throw new PlannerLimitReachedException();
                }

                break;
            }

            var snapshot = session.Snapshot();
            var tightConnections = session.Draft is null
                ? new Dictionary<string, string>()
                : await travel.TightConnectionsAsync(session.Draft, cancellationToken);
            var turn = await model.NextAsync(
                new PlannerPrompt(
                    PlannerInstructions.Build(snapshot, today, session.IsNewTrip, language, tightConnections) + Environment.NewLine + context,
                    [.. messages],
                    PlannerTools.DefinitionsFor(session),
                    snapshot,
                    page),
                cancellationToken);

            if (turn.ToolCalls.Count == 0)
            {
                return Reply(turn.Text, session, message);
            }

            var results = new List<PlannerToolResult>();

            foreach (var toolCall in turn.ToolCalls)
            {
                results.Add(await tools.RunAsync(toolCall, session, rates, cancellationToken));
            }

            messages.Add(new ModelToolCalls(turn.ToolCalls));
            messages.Add(new ToolResults(results));
        }

        return Reply(
            PlannerLanguage.IsChinese(message)
                ? "我先排好一個草稿了，看看下面的變更，或告訴我要怎麼調整。"
                : "I have a draft ready. Review the changes below, or tell me what to adjust.",
            session,
            message);
    }

    private async Task ApplyChangesAsync(Trip trip, IEnumerable<PlanChangeDto> changes, CancellationToken cancellationToken)
    {
        var rates = await exchangeRateProvider.GetLatestAsync(cancellationToken);

        foreach (var change in changes)
        {
            switch (change.Kind)
            {
                case PlanChangeKind.Add:
                    var place = await placeResolver.ResolveAsync(change.Place?.PlaceId, null, null, cancellationToken);
                    trip.AddActivity(
                        change.Name,
                        change.Date,
                        new TimeSlot(change.StartTime, change.EndTime),
                        CostMapping.ToCost(change.Cost, change.Currency, rates),
                        place,
                        new ActivityDetails(change.Category));
                    break;

                case PlanChangeKind.Move:
                    trip.MoveActivity(ExistingId(change.Ref), change.Date, change.StartTime);
                    break;

                case PlanChangeKind.Remove:
                    trip.RemoveActivity(ExistingId(change.Ref));
                    break;

                default:
                    throw new DomainException("Unknown plan change.", ErrorCodes.UnknownPlanChange);
            }
        }
    }

    private static void ValidateCount(IReadOnlyCollection<PlanChangeDto> changes)
    {
        if (changes.Count > PlanDraft.MaxChanges)
        {
            throw new DomainException(
                $"A plan cannot have more than {PlanDraft.MaxChanges} changes.",
                ErrorCodes.PlanTooManyChanges,
                new Dictionary<string, object> { ["maxChanges"] = PlanDraft.MaxChanges });
        }
    }

    private static string Validate(PlanRequestDto request)
    {
        var message = request.Message?.Trim() ?? string.Empty;

        if (message.Length == 0)
        {
            throw new DomainException("Tell the planner what you would like.", ErrorCodes.PlannerMessageRequired);
        }

        if (message.Length > MaxMessageLength)
        {
            throw new DomainException(
                $"A message cannot exceed {MaxMessageLength} characters.",
                ErrorCodes.PlannerMessageTooLong,
                new Dictionary<string, object> { ["maxLength"] = MaxMessageLength });
        }

        if (request.History.Count > MaxHistoryMessages)
        {
            throw new DomainException(
                $"The conversation cannot have more than {MaxHistoryMessages} messages. Start a new chat.",
                ErrorCodes.ConversationTooLong,
                new Dictionary<string, object> { ["maxMessages"] = MaxHistoryMessages });
        }

        if (request.History.Any(item => item.Text.Length > MaxMessageLength * 4))
        {
            throw new DomainException("A message in the conversation is too long.", ErrorCodes.ConversationMessageTooLong);
        }

        return message;
    }

    private static PlanReplyDto Reply(string? text, PlannerSession session, string message) => new()
    {
        Message = string.IsNullOrWhiteSpace(text)
            ? PlannerLanguage.IsChinese(message) ? "這是我的提議，看看下面的變更。" : "Here is my proposal. Review the changes below."
            : text.Trim(),
        Trip = session.NewTrip,
        Changes = [.. session.Draft?.Changes ?? []],
    };


    private static Guid ExistingId(string reference) =>
        Guid.TryParse(reference, out var id)
            ? id
            : throw new DomainException(
                $"\"{reference}\" is not an activity of this trip.",
                ErrorCodes.NotATripActivity,
                new Dictionary<string, object> { ["reference"] = reference });
}
