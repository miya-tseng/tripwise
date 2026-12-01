using TripWise.Application.Dtos;

namespace TripWise.Application.Planning;

public interface IPlannerConversationStore
{
    Task<IReadOnlyList<PlannerMessageDto>> GetAsync(Guid? tripId, CancellationToken cancellationToken = default);

    Task SaveAsync(Guid? tripId, IReadOnlyList<PlannerMessageDto> messages, CancellationToken cancellationToken = default);
}
