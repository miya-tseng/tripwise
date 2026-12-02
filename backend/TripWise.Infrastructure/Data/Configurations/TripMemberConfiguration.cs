using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TripWise.Domain;

namespace TripWise.Infrastructure.Data.Configurations;

public class TripMemberConfiguration : IEntityTypeConfiguration<TripMember>
{
    public void Configure(EntityTypeBuilder<TripMember> builder)
    {
        builder.ToTable("TripMembers");

        builder.HasKey(member => member.Id);

        builder.Property(member => member.Id).ValueGeneratedNever();

        builder.Property(member => member.Role)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasIndex(ActivityConfiguration.TripIdColumn, nameof(TripMember.UserId)).IsUnique();

        builder.HasIndex(member => member.UserId);
    }
}
