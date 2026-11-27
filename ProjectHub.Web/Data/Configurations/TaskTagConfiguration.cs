using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Data.Configurations;

public class TaskTagConfiguration : IEntityTypeConfiguration<TaskTag>
{
    public void Configure(EntityTypeBuilder<TaskTag> builder)
    {
        builder.HasKey(taskTag => new { taskTag.TaskId, taskTag.TagId });
        builder.HasIndex(taskTag => taskTag.TagId);
    }
}
