using TripWise.Application.Dtos;
using TripWise.Domain;

namespace TripWise.Application.Planning;

public class PlannerConversationService(ITripRepository repository, IPlannerConversationStore store)
{
    public const int MaxMessages = 60;
    public const int MaxTextLength = PlannerService.MaxMessageLength * 4;

    public async Task<PlannerConversationDto> GetAsync(Guid? tripId, CancellationToken cancellationToken = default)
    {
        await EnsureTripExistsAsync(tripId, cancellationToken);

        return new PlannerConversationDto { Messages = [.. await store.GetAsync(tripId, cancellationToken)] };
    }

    public async Task SaveAsync(Guid? tripId, PlannerConversationDto conversation, CancellationToken cancellationToken = default)
    {
        await EnsureTripExistsAsync(tripId, cancellationToken);

        if (conversation.Messages.Any(message => !Enum.IsDefined(message.Role)))
        {
            throw new DomainException("A message has an unknown role.", ErrorCodes.UnknownMessageRole);
        }

        if (conversation.Messages.Any(message => message.Text.Length > MaxTextLength))
        {
            throw new DomainException(
                $"A message cannot exceed {MaxTextLength} characters.",
                ErrorCodes.PlannerMessageTooLong,
                new Dictionary<string, object> { ["maxLength"] = MaxTextLength });
        }

        await store.SaveAsync(tripId, conversation.Messages.TakeLast(MaxMessages).ToList(), cancellationToken);
    }

    private async Task EnsureTripExistsAsync(Guid? tripId, CancellationToken cancellationToken)
    {
        if (tripId is { } id)
        {
            await repository.GetRequiredAsync(id, cancellationToken);
        }
    }
}
