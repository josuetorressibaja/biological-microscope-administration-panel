using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence.Configurations;

internal sealed class SlideUsageConfiguration : IEntityTypeConfiguration<SlideUsage>
{
    public void Configure(EntityTypeBuilder<SlideUsage> builder)
    {
        builder.ToTable("uso_lamina");
        builder.HasKey(u => new { u.Date, u.SlideId, u.Event });

        builder.Property(u => u.Date).HasColumnName("fecha");
        builder.Property(u => u.SlideId).HasColumnName("lamina_id");
        builder.Property(u => u.Event)
            .HasColumnName("evento")
            .HasMaxLength(20)
            .HasConversion<string>();
        builder.Property(u => u.Count).HasColumnName("cantidad");

        builder.HasOne<Slide>()
            .WithMany()
            .HasForeignKey(u => u.SlideId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
