using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheEverythingApp.Application.Features.Body;

namespace TheEverythingApp.Infrastructure.Persistence.Configurations;

public class BodyMeasurementConfiguration : IEntityTypeConfiguration<BodyMeasurement>
{
	public void Configure(EntityTypeBuilder<BodyMeasurement> builder)
	{
		builder.HasKey(x => x.Id);

		builder.Property(x => x.Date)
			.IsRequired();

		builder.Property(x => x.Value)
			.IsRequired()
			.HasPrecision(7, 2);

		builder.Property(x => x.Notes)
			.HasMaxLength(200);

		builder.Property(x => x.CreatedAt)
			.IsRequired();

		// One measurement per measure and day.
		builder.HasIndex(x => new { x.BodyMeasureId, x.Date })
			.IsUnique();
	}
}
