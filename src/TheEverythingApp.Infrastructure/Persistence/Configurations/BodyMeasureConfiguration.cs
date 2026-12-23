using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheEverythingApp.Application.Features.Body;

namespace TheEverythingApp.Infrastructure.Persistence.Configurations;

public class BodyMeasureConfiguration : IEntityTypeConfiguration<BodyMeasure>
{
	public void Configure(EntityTypeBuilder<BodyMeasure> builder)
	{
		builder.HasKey(m => m.Id);

		builder.Property(m => m.Name)
			.IsRequired()
			.HasMaxLength(30);

		builder.Property(m => m.Unit)
			.IsRequired()
			.HasMaxLength(10);

		builder.Property(m => m.Goal)
			.IsRequired()
			.HasMaxLength(10)
			.HasConversion<string>();

		builder.Property(m => m.TargetValue)
			.HasPrecision(7, 2);

		builder.Property(m => m.IsActive)
			.IsRequired();

		builder.Property(m => m.CreatedAt)
			.IsRequired();

		// Deleting a measure deletes its measurements; the page asks first.
		builder.HasMany(m => m.Measurements)
			.WithOne(x => x.BodyMeasure)
			.HasForeignKey(x => x.BodyMeasureId)
			.OnDelete(DeleteBehavior.Cascade);
	}
}
