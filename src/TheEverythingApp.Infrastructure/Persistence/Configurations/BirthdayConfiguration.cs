using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TheEverythingApp.Application.Features.Birthdays;

namespace TheEverythingApp.Infrastructure.Persistence.Configurations;

public class BirthdayConfiguration : IEntityTypeConfiguration<Birthday>
{
	public void Configure(EntityTypeBuilder<Birthday> builder)
	{
		builder.HasKey(b => b.Id);

		builder.Property(b => b.Name)
			.IsRequired()
			.HasMaxLength(50);

		builder.Property(b => b.Month)
			.IsRequired();

		builder.Property(b => b.Day)
			.IsRequired();

		builder.Property(b => b.Notes)
			.HasMaxLength(500);

		builder.Property(b => b.CreatedAt)
			.IsRequired();
	}
}
