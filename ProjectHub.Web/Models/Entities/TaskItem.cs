using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using ProjectHub.Web.Time;

namespace ProjectHub.Web.Models.Entities;

public class TaskItem
{
    public int Id { get; set; }

    [Required, StringLength(160)]
    public string Title { get; set; } = string.Empty;

    [StringLength(3000)]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    public DateOnly StartDate { get; set; } = AppClock.Today;

    [DataType(DataType.Date)]
    public DateOnly? DueDate { get; set; }

    public ProjectTaskStatus Status { get; set; } = ProjectTaskStatus.Pending;

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public int ProjectId { get; set; }

    public Project Project { get; set; } = null!;

    public string? AssigneeId { get; set; }

    public IdentityUser? Assignee { get; set; }

    public ICollection<TaskTag> TaskTags { get; set; } = new List<TaskTag>();
}
