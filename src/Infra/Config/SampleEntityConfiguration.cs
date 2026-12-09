using Domain.SampleEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Config;

internal sealed class SampleEntityConfiguration : AbstractConfiguration<SampleEntity>
{
    public override void Configure(EntityTypeBuilder<SampleEntity> builder)
    {
        base.Configure(builder);

        builder.ToTable("sample_entities");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.HasIndex(e => new { e.TenantId, e.Id });

        builder.Property(e => e.Name).IsRequired().HasMaxLength(SampleEntityName.MaxLength);
        builder.Property(e => e.Description).HasMaxLength(SampleEntity.DescriptionMaxLength);
    }
}
