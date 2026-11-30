using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Time;

namespace ProjectHub.Web.Models.DTOs.Tasks;

public class TaskListDto
{
    public int Id { get; set; }

    public int ProjectId { get; set; }

    public string ProjectName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public ProjectTaskStatus Status { get; set; }

    public TaskPriority Priority { get; set; }

    public string? AssigneeId { get; set; }

    public string? AssigneeName { get; set; }

    public List<string> TagNames { get; set; } = [];

    public bool IsOverdue => DueDate.HasValue
        && DueDate.Value < AppClock.Today
        && Status != ProjectTaskStatus.Completed;
}
