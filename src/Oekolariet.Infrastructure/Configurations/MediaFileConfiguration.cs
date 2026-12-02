using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oekolariet.Domain.Aggregates.MediaFiles;

namespace Oekolariet.Infrastructure.Configurations;

internal sealed class MediaFileConfiguration : IEntityTypeConfiguration<MediaFile>
{
    public void Configure(EntityTypeBuilder<MediaFile> builder)
    {
        builder.ToTable("MediaFiles");

        // The id is made in the handler (Guid.NewGuid), not by the database
        builder.HasKey(media => media.Id);
        builder.Property(media => media.Id).ValueGeneratedNever();

        builder.Property(media => media.ContentType)
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(media => media.SizeBytes).IsRequired();

        // The image bytes. byte[] becomes varbinary(max) in SQL Server.
        builder.Property(media => media.Data).IsRequired();

        builder.Property(media => media.CreatedAt).IsRequired();
    }
}
