using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Models.DTOs.Dashboard;

public class DashboardDto
{
    public int TotalProjects { get; set; }

    public int ActiveProjects { get; set; }

    public int TotalTasks { get; set; }

    public int PendingTasks { get; set; }

    public int InProgressTasks { get; set; }

    public int CompletedTasks { get; set; }

    public int OverdueTasks { get; set; }

    public int CompletedPercentage => ProgressCalculator.Percentage(CompletedTasks, TotalTasks);

    public IReadOnlyList<DashboardProjectDto> Projects { get; set; } = [];

    public IReadOnlyList<UpcomingTaskDto> UpcomingTasks { get; set; } = [];
}

public class DashboardProjectDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ProjectStatus Status { get; set; }

    public int TaskCount { get; set; }

    public int CompletedTaskCount { get; set; }

    public int ProgressPercentage => ProgressCalculator.Percentage(CompletedTaskCount, TaskCount);
}

public class UpcomingTaskDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string ProjectName { get; set; } = string.Empty;

    public DateOnly? DueDate { get; set; }
}
