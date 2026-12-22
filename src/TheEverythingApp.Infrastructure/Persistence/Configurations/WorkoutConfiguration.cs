using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheEverythingApp.Application.Features.Workouts;

namespace TheEverythingApp.Infrastructure.Persistence.Configurations;

public class WorkoutConfiguration : IEntityTypeConfiguration<Workout>
{
	public void Configure(EntityTypeBuilder<Workout> builder)
	{
		builder.HasKey(w => w.Id);

		builder.Property(w => w.Date)
			.IsRequired();

		builder.Property(w => w.Notes)
			.HasMaxLength(500);

		builder.Property(w => w.CreatedAt)
			.IsRequired();

		builder.HasIndex(w => w.Date);
	}
}
