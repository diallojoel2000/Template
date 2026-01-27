using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public class ChangeLogConfiguration : IEntityTypeConfiguration<ChangeLog>
{
    public void Configure(EntityTypeBuilder<ChangeLog> builder)
    {
        builder.HasKey(cl => cl.Id);
        builder.Property(cl => cl.EntityName).IsRequired().HasMaxLength(200);
        builder.Property(cl => cl.PropertyName).IsRequired().HasMaxLength(200);
        builder.Property(cl => cl.PrimaryKeyValue).IsRequired().HasMaxLength(200);
        builder.Property(cl => cl.OldValue).HasMaxLength(4000);
        builder.Property(cl => cl.NewValue).HasMaxLength(4000);
        builder.Property(cl => cl.DateChanged).IsRequired();
    }
}
