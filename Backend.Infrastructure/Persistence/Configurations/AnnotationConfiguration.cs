using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.Entities;
using UCR.EB.BioMicroscopeAdmin.Backend.Domain.ValueObjects;

namespace UCR.EB.BioMicroscopeAdmin.Backend.Infrastructure.Persistence.Configurations;

internal sealed class AnnotationConfiguration : IEntityTypeConfiguration<Annotation>
{
    public void Configure(EntityTypeBuilder<Annotation> builder)
    {
        builder.ToTable("anotacion");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.ImageId).HasColumnName("imagen_id");
        builder.Property(a => a.Position).HasColumnName("posicion");

        builder.Property(a => a.Label)
            .HasColumnName("etiqueta")
            .HasMaxLength(AnnotationLabel.MaxLength)
            .IsRequired()
            .HasConversion(new ValueConverter<AnnotationLabel, string>(
                vo => vo.Value,
                s => AnnotationLabel.Create(s)));

        builder.Property(a => a.Description)
            .HasColumnName("descripcion")
            .IsRequired(false)
            .HasConversion(new ValueConverter<Text?, string?>(
                vo => vo == null ? null : vo.Value,
                s => s == null ? null : Text.Create(s)));

        builder.Property(a => a.X).HasColumnName("x");
        builder.Property(a => a.Y).HasColumnName("y");
        builder.Property(a => a.Radius).HasColumnName("radio");

        builder.HasOne<Image>()
            .WithMany(i => i.Annotations)
            .HasForeignKey(a => a.ImageId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
