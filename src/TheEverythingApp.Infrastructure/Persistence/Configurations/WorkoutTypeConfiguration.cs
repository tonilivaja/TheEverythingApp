using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheEverythingApp.Application.Features.Workouts;

namespace TheEverythingApp.Infrastructure.Persistence.Configurations;

public class WorkoutTypeConfiguration : IEntityTypeConfiguration<WorkoutType>
{
	public void Configure(EntityTypeBuilder<WorkoutType> builder)
	{
		builder.HasKey(t => t.Id);

		builder.Property(t => t.Name)
			.IsRequired()
			.HasMaxLength(40);

		builder.Property(t => t.Kind)
			.IsRequired()
			.HasMaxLength(10)
			.HasConversion<string>();

		// PostgreSQL text[] with the names of the muscle groups.
		builder.PrimitiveCollection(t => t.MuscleGroups)
			.IsRequired()
			.ElementType(e => e.HasConversion<string>());

		builder.Property(t => t.IsActive)
			.IsRequired();

		builder.Property(t => t.CreatedAt)
			.IsRequired();

		// A type with workouts cannot be deleted; it is set inactive instead.
		builder.HasMany(t => t.Workouts)
			.WithOne(w => w.WorkoutType)
			.HasForeignKey(w => w.WorkoutTypeId)
			.OnDelete(DeleteBehavior.Restrict);
	}
}
