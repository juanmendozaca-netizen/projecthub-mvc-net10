using Microsoft.EntityFrameworkCore;
using Xunit;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Services.Dashboard;
using ProjectHub.Web.Time;

namespace ProjectHub.Tests.Services;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetForOwnerAsync_CountsOverdueTasksExcludesCompletedAndOrdersUpcomingTasks()
    {
        using var fixture = new ServiceTestFixture();
        var today = AppClock.Today;
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto propio",
            OwnerId = "owner-1",
            Tasks =
            [
                new TaskItem { Title = "Vencida pendiente", Status = ProjectTaskStatus.Pending, DueDate = today.AddDays(-1) },
                new TaskItem { Title = "Vencida completada", Status = ProjectTaskStatus.Completed, DueDate = today.AddDays(-1) },
                new TaskItem { Title = "Mañana", Status = ProjectTaskStatus.InProgress, DueDate = today.AddDays(1) },
                new TaskItem { Title = "Hoy", Status = ProjectTaskStatus.Pending, DueDate = today },
                new TaskItem { Title = "Sin fecha", Status = ProjectTaskStatus.Pending }
            ]
        });
        await fixture.DbContext.SaveChangesAsync();

        var dashboard = await new DashboardService(fixture.DbContext).GetForOwnerAsync("owner-1");

        Assert.Equal(1, dashboard.OverdueTasks);
        Assert.Equal(new[] { "Hoy", "Mañana" }, dashboard.UpcomingTasks.Select(task => task.Title));
    }

    [Fact]
    public async Task GetForOwnerAsync_OnlyCountsAndReturnsTasksFromOwnersProjects()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.AddRange(
            new Project
            {
                Name = "Proyecto propio",
                OwnerId = "owner-1",
                Status = ProjectStatus.Active,
                Tasks =
                [
                    new TaskItem { Title = "Pendiente", Status = ProjectTaskStatus.Pending },
                    new TaskItem { Title = "Completada", Status = ProjectTaskStatus.Completed },
                    new TaskItem { Title = "En progreso", Status = ProjectTaskStatus.InProgress }
                ]
            },
            new Project
            {
                Name = "Proyecto ajeno",
                OwnerId = "owner-2",
                Status = ProjectStatus.Active,
                Tasks = [new TaskItem { Title = "No visible", Status = ProjectTaskStatus.Pending }]
            },
            new Project { Name = "Sin tareas", OwnerId = "owner-1", Status = ProjectStatus.Active });
        await fixture.DbContext.SaveChangesAsync();

        var service = new DashboardService(fixture.DbContext);
        var dashboard = await service.GetForOwnerAsync("owner-1");

        Assert.Equal(2, dashboard.TotalProjects);
        Assert.Equal(2, dashboard.ActiveProjects);
        Assert.Equal(3, dashboard.TotalTasks);
        Assert.Equal(1, dashboard.PendingTasks);
        Assert.Equal(1, dashboard.InProgressTasks);
        Assert.Equal(1, dashboard.CompletedTasks);
        Assert.DoesNotContain(dashboard.UpcomingTasks, task => task.Title == "No visible");
        Assert.Equal(33, Assert.Single(dashboard.Projects, project => project.Name == "Proyecto propio").ProgressPercentage);
        Assert.Equal(0, Assert.Single(dashboard.Projects, project => project.Name == "Sin tareas").ProgressPercentage);
    }

    [Fact]
    public async Task GetForOwnerAsync_CalculatesCompletedProjectProgressAndKeepsProjectsOwnerScoped()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.AddRange(
            new Project
            {
                Name = "Mitad completado",
                OwnerId = "owner-1",
                Tasks =
                [
                    new TaskItem { Title = "Terminada", Status = ProjectTaskStatus.Completed },
                    new TaskItem { Title = "Pendiente", Status = ProjectTaskStatus.Pending }
                ]
            },
            new Project
            {
                Name = "Proyecto ajeno",
                OwnerId = "owner-2",
                Tasks = [new TaskItem { Title = "Ajena", Status = ProjectTaskStatus.Completed }]
            });
        await fixture.DbContext.SaveChangesAsync();

        var dashboard = await new DashboardService(fixture.DbContext).GetForOwnerAsync("owner-1");

        var project = Assert.Single(dashboard.Projects);
        Assert.Equal("Mitad completado", project.Name);
        Assert.Equal(50, project.ProgressPercentage);
        Assert.DoesNotContain(dashboard.Projects, item => item.Name == "Proyecto ajeno");
    }
}
