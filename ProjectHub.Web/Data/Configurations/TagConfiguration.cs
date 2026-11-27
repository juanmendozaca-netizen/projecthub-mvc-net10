using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Data.Configurations;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.HasKey(tag => tag.Id);

        builder.Property(tag => tag.Name)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasIndex(tag => new { tag.OwnerId, tag.Name })
            .IsUnique();

        builder.HasOne(tag => tag.Owner)
            .WithMany()
            .HasForeignKey(tag => tag.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(tag => tag.TaskTags)
            .WithOne(taskTag => taskTag.Tag)
            .HasForeignKey(taskTag => taskTag.TagId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
