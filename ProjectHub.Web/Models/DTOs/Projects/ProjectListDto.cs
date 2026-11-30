using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Models.DTOs.Projects;

public class ProjectListDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? DueDate { get; set; }

    public ProjectStatus Status { get; set; }

    public int TaskCount { get; set; }

    public int CompletedTaskCount { get; set; }

    public int ProgressPercentage => ProgressCalculator.Percentage(CompletedTaskCount, TaskCount);
}
