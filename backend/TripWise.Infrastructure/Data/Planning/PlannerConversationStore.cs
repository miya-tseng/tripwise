using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TripWise.Application.Access;
using TripWise.Application.Dtos;
using TripWise.Application.Planning;

namespace TripWise.Infrastructure.Data.Planning;

public class PlannerConversationStore(AppDbContext dbContext, TimeProvider timeProvider, ICurrentUser currentUser) : IPlannerConversationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<PlannerMessageDto>> GetAsync(Guid? tripId, CancellationToken cancellationToken = default)
    {
        var record = await dbContext.Set<PlannerConversationRecord>()
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Scope == PlannerConversationRecord.ScopeOf(currentUser.RequiredId, tripId), cancellationToken);

        return record is null
            ? []
            : JsonSerializer.Deserialize<List<PlannerMessageDto>>(record.Messages, JsonOptions) ?? [];
    }

    public async Task SaveAsync(Guid? tripId, IReadOnlyList<PlannerMessageDto> messages, CancellationToken cancellationToken = default)
    {
        var scope = PlannerConversationRecord.ScopeOf(currentUser.RequiredId, tripId);
        var conversations = dbContext.Set<PlannerConversationRecord>();
        var record = await conversations.FirstOrDefaultAsync(item => item.Scope == scope, cancellationToken);

        if (messages.Count == 0)
        {
            if (record is not null)
            {
                conversations.Remove(record);
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return;
        }

        if (record is null)
        {
            record = new PlannerConversationRecord { Scope = scope, TripId = tripId };
            conversations.Add(record);
        }

        record.Messages = JsonSerializer.Serialize(messages, JsonOptions);
        record.UpdatedAt = timeProvider.GetUtcNow();
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
