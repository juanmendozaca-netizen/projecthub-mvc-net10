using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.DTOs.Dashboard;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Time;

namespace ProjectHub.Web.Services.Dashboard;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _dbContext;

    public DashboardService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardDto> GetForOwnerAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        var projects = _dbContext.Projects
            .AsNoTracking()
            .Where(project => project.OwnerId == ownerId);
        var tasks = _dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.Project.OwnerId == ownerId);
        var today = AppClock.Today;

        var result = new DashboardDto
        {
            TotalProjects = await projects.CountAsync(cancellationToken),
            ActiveProjects = await projects.CountAsync(project => project.Status == ProjectStatus.Active, cancellationToken),
            TotalTasks = await tasks.CountAsync(cancellationToken),
            PendingTasks = await tasks.CountAsync(task => task.Status == ProjectTaskStatus.Pending, cancellationToken),
            InProgressTasks = await tasks.CountAsync(task => task.Status == ProjectTaskStatus.InProgress, cancellationToken),
            CompletedTasks = await tasks.CountAsync(task => task.Status == ProjectTaskStatus.Completed, cancellationToken),
            OverdueTasks = await tasks.CountAsync(task => task.DueDate < today && task.Status != ProjectTaskStatus.Completed, cancellationToken),
            Projects = await projects
                .OrderBy(project => project.Name)
                .Select(project => new DashboardProjectDto
                {
                    Id = project.Id,
                    Name = project.Name,
                    Status = project.Status,
                    TaskCount = project.Tasks.Count,
                    CompletedTaskCount = project.Tasks.Count(task => task.Status == ProjectTaskStatus.Completed)
                })
                .ToListAsync(cancellationToken),
            UpcomingTasks = await tasks
                .Where(task => task.DueDate.HasValue && task.DueDate.Value >= today && task.Status != ProjectTaskStatus.Completed)
                .OrderBy(task => task.DueDate)
                .ThenBy(task => task.Title)
                .Select(task => new UpcomingTaskDto
                {
                    Id = task.Id,
                    Title = task.Title,
                    ProjectName = task.Project.Name,
                    DueDate = task.DueDate
                })
                .Take(5)
                .ToListAsync(cancellationToken)
        };

        return result;
    }
}
