using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheEverythingApp.Application.Features.Habits;
using TheEverythingApp.Contracts.Features.Habits;

namespace TheEverythingApp.Infrastructure.Persistence.Configurations;

public class HabitConfiguration : IEntityTypeConfiguration<Habit>
{
	public void Configure(EntityTypeBuilder<Habit> builder)
	{
		builder.HasKey(h => h.Id);

		builder.Property(h => h.Name)
			.IsRequired()
			.HasMaxLength(25);

		builder.Property(h => h.Description)
			.HasMaxLength(50);

		builder.Property(h => h.TrackingType)
			.IsRequired()
			.HasConversion<string>();

		builder.Property(h => h.TargetValue)
			.HasPrecision(10, 2);

		builder.Property(h => h.TargetUnit)
			.HasMaxLength(10);

		builder.Property(h => h.IsActive)
			.IsRequired()
			.HasDefaultValue(true);

		builder.Property(h => h.CreatedAt)
			.IsRequired();

		// Existing rows get 0, so they keep the order by name (the second sort key).
		builder.Property(h => h.SortOrder)
			.IsRequired();

		builder.Property(h => h.GoalDirection)
			.IsRequired()
			.HasMaxLength(10)
			.HasConversion<string>()
			.HasDefaultValue(GoalDirection.AtLeast)
			.HasSentinel((GoalDirection)(-1));

		builder.Property(h => h.UsesLabels)
			.IsRequired();

		builder.Property(h => h.LinkedToWorkouts)
			.IsRequired();

		builder.HasMany(h => h.Entries)
			.WithOne(e => e.Habit)
			.HasForeignKey(e => e.HabitId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
