using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Data.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.HasKey(task => task.Id);

        builder.Property(task => task.Title)
            .HasMaxLength(160)
            .IsRequired();

        builder.Property(task => task.Description)
            .HasMaxLength(3000);

        builder.Property(task => task.Status)
            .HasConversion<int>()
            .HasDefaultValue(ProjectTaskStatus.Pending);

        builder.Property(task => task.Priority)
            .HasConversion<int>();

        builder.HasIndex(task => new { task.ProjectId, task.Status });
        builder.HasIndex(task => new { task.ProjectId, task.DueDate });
        builder.HasIndex(task => new { task.AssigneeId, task.Status });

        builder.HasOne(task => task.Assignee)
            .WithMany()
            .HasForeignKey(task => task.AssigneeId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(task => task.TaskTags)
            .WithOne(taskTag => taskTag.Task)
            .HasForeignKey(taskTag => taskTag.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
