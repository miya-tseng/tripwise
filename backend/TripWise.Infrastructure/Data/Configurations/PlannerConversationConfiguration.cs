using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripWise.Domain;
using TripWise.Infrastructure.Data.Planning;

namespace TripWise.Infrastructure.Data.Configurations;

public class PlannerConversationConfiguration : IEntityTypeConfiguration<PlannerConversationRecord>
{
    public void Configure(EntityTypeBuilder<PlannerConversationRecord> builder)
    {
        builder.ToTable("PlannerConversations");

        builder.HasKey(conversation => conversation.Scope);

        builder.Property(conversation => conversation.Scope).HasMaxLength(40);

        builder.Property(conversation => conversation.Messages)
            .HasColumnType("jsonb")
            .IsRequired();

        builder.HasOne<Trip>()
            .WithMany()
            .HasForeignKey(conversation => conversation.TripId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
