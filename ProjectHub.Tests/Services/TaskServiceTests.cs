using Xunit;
using Microsoft.AspNetCore.Identity;
using ProjectHub.Web.Models.DTOs.Tasks;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Services.Tasks;

namespace ProjectHub.Tests.Services;

public class TaskServiceTests
{
    [Fact]
    public async Task GetAssignedToUserAsync_ReturnsOnlyTasksAssignedToThatUser()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto compartido",
            OwnerId = "owner-1",
            Tasks =
            [
                new TaskItem { Title = "Asignada", AssigneeId = "assignee-1" },
                new TaskItem { Title = "No asignada", AssigneeId = "assignee-2" }
            ]
        });
        await fixture.DbContext.SaveChangesAsync();

        var service = new TaskService(fixture.DbContext, fixture.Mapper);
        var tasks = await service.GetAssignedToUserAsync("assignee-1", status: null);

        var task = Assert.Single(tasks);
        Assert.Equal("Asignada", task.Title);
    }

    [Fact]
    public async Task GetByIdAsync_AllowsOwnerAndAssigneeButDeniesUnrelatedUser()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto privado",
            OwnerId = "owner-1",
            Tasks = [new TaskItem { Title = "Tarea asignada", AssigneeId = "assignee-1" }]
        });
        await fixture.DbContext.SaveChangesAsync();
        var taskId = fixture.DbContext.Tasks.Single().Id;
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        var ownerView = await service.GetByIdAsync(taskId, "owner-1");
        var assigneeView = await service.GetByIdAsync(taskId, "assignee-1");
        var unrelatedView = await service.GetByIdAsync(taskId, "other-user");

        Assert.NotNull(ownerView);
        Assert.NotNull(assigneeView);
        Assert.Null(unrelatedView);
    }

    [Fact]
    public async Task UpdateStatusAsync_AllowsOwnerOrAssigneeAndDeniesUnrelatedUser()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto privado",
            OwnerId = "owner-1",
            Tasks = [new TaskItem { Title = "Tarea asignada", AssigneeId = "assignee-1" }]
        });
        await fixture.DbContext.SaveChangesAsync();
        var taskId = fixture.DbContext.Tasks.Single().Id;
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        var denied = await service.UpdateStatusAsync(taskId, "other-user", ProjectTaskStatus.Completed);
        var assignedUserUpdated = await service.UpdateStatusAsync(taskId, "assignee-1", ProjectTaskStatus.InProgress);
        var taskAfterUpdate = fixture.DbContext.Tasks.Single();

        Assert.False(denied);
        Assert.True(assignedUserUpdated);
        Assert.Equal(ProjectTaskStatus.InProgress, taskAfterUpdate.Status);
        Assert.False(await service.UpdateStatusAsync(taskId, "owner-1", (ProjectTaskStatus)999));
    }

    [Fact]
    public async Task GetForEditAndDeleteAsync_DenyAssigneeWhoDoesNotOwnProject()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto privado",
            OwnerId = "owner-1",
            Tasks = [new TaskItem { Title = "Tarea asignada", AssigneeId = "assignee-1" }]
        });
        await fixture.DbContext.SaveChangesAsync();
        var taskId = fixture.DbContext.Tasks.Single().Id;
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        var editForm = await service.GetForEditAsync(taskId, "assignee-1");
        var deleted = await service.DeleteAsync(taskId, "assignee-1");

        Assert.Null(editForm);
        Assert.False(deleted);
        Assert.Single(fixture.DbContext.Tasks);
    }

    [Fact]
    public async Task GetForOwnerAsync_OnlyReturnsTasksFromOwnersProjects()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.AddRange(
            new Project
            {
                Name = "Proyecto propio",
                OwnerId = "owner-1",
                Tasks = [new TaskItem { Title = "Tarea propia" }]
            },
            new Project
            {
                Name = "Proyecto ajeno",
                OwnerId = "owner-2",
                Tasks = [new TaskItem { Title = "Tarea ajena" }]
            });
        await fixture.DbContext.SaveChangesAsync();

        var service = new TaskService(fixture.DbContext, fixture.Mapper);
        var tasks = await service.GetForOwnerAsync(
            "owner-1", projectId: null, tagId: null, status: null, priority: null, searchTerm: null);

        var task = Assert.Single(tasks);
        Assert.Equal("Tarea propia", task.Title);
    }

    [Fact]
    public async Task GetForOwnerAsync_WithTagFilterOnlyReturnsTasksMatchingOwnerTag()
    {
        using var fixture = new ServiceTestFixture();
        var ownTag = new Tag { Name = "Backend", OwnerId = "owner-1" };
        var anotherOwnerTag = new Tag { Name = "Frontend", OwnerId = "owner-2" };
        var ownProject = new Project
        {
            Name = "Proyecto propio",
            OwnerId = "owner-1",
            Tasks =
            [
                new TaskItem { Title = "Con etiqueta propia", TaskTags = [new TaskTag { Tag = ownTag }] },
                new TaskItem { Title = "Con etiqueta ajena", TaskTags = [new TaskTag { Tag = anotherOwnerTag }] }
            ]
        };
        fixture.DbContext.Projects.Add(ownProject);
        await fixture.DbContext.SaveChangesAsync();

        var service = new TaskService(fixture.DbContext, fixture.Mapper);
        var tasks = await service.GetForOwnerAsync(
            "owner-1", projectId: null, tagId: ownTag.Id, status: null, priority: null, searchTerm: null);

        var task = Assert.Single(tasks);
        Assert.Equal("Con etiqueta propia", task.Title);
        Assert.Equal("Backend", Assert.Single(task.TagNames));
    }

    [Fact]
    public async Task CreateAsync_RejectsTagOwnedByAnotherUser()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto propio",
            OwnerId = "owner-1"
        });
        fixture.DbContext.Tags.Add(new Tag
        {
            Name = "No autorizada",
            OwnerId = "owner-2"
        });
        await fixture.DbContext.SaveChangesAsync();
        var projectId = fixture.DbContext.Projects.Single().Id;
        var tagId = fixture.DbContext.Tags.Single().Id;

        var service = new TaskService(fixture.DbContext, fixture.Mapper);
        var createdId = await service.CreateAsync(
            new TaskFormDto
            {
                ProjectId = projectId,
                Title = "Tarea inválida",
                SelectedTagIds = [tagId]
            },
            "owner-1");

        Assert.Null(createdId);
        Assert.Empty(fixture.DbContext.Tasks);
    }

    [Fact]
    public async Task CreateAsync_PersistsSelectedOwnedTags()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project
        {
            Name = "Proyecto propio",
            OwnerId = "owner-1"
        });
        fixture.DbContext.Tags.Add(new Tag
        {
            Name = "Backend",
            OwnerId = "owner-1"
        });
        await fixture.DbContext.SaveChangesAsync();
        var projectId = fixture.DbContext.Projects.Single().Id;
        var tagId = fixture.DbContext.Tags.Single().Id;

        var service = new TaskService(fixture.DbContext, fixture.Mapper);
        var createdId = await service.CreateAsync(
            new TaskFormDto
            {
                ProjectId = projectId,
                Title = "Tarea con etiqueta",
                SelectedTagIds = [tagId, tagId]
            },
            "owner-1");

        Assert.NotNull(createdId);
        var taskTag = Assert.Single(fixture.DbContext.TaskTags);
        Assert.Equal(tagId, taskTag.TagId);
    }

    [Fact]
    public async Task UpdateAsync_WithNullTagSelectionRemovesAllTags()
    {
        using var fixture = new ServiceTestFixture();
        var task = new TaskItem
        {
            Title = "Con etiqueta",
            TaskTags = [new TaskTag { Tag = new Tag { Name = "Backend", OwnerId = "owner-1" } }]
        };
        fixture.DbContext.Projects.Add(new Project { Name = "Propio", OwnerId = "owner-1", Tasks = [task] });
        await fixture.DbContext.SaveChangesAsync();
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        var updated = await service.UpdateAsync(
            task.Id,
            new TaskFormDto { ProjectId = task.ProjectId, Title = "Sin etiqueta", SelectedTagIds = null },
            "owner-1");

        Assert.True(updated);
        Assert.Empty(fixture.DbContext.TaskTags);
    }

    [Fact]
    public async Task CreateAsync_AssignsByEmailIgnoringCaseAndSpaces()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Users.Add(new IdentityUser
        {
            Id = "assignee-1",
            Email = "persona@example.com",
            NormalizedEmail = "PERSONA@EXAMPLE.COM"
        });
        var project = new Project { Name = "Propio", OwnerId = "owner-1" };
        fixture.DbContext.Projects.Add(project);
        await fixture.DbContext.SaveChangesAsync();
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        var createdId = await service.CreateAsync(
            new TaskFormDto { ProjectId = project.Id, Title = "Asignada", AssigneeEmail = "  Persona@Example.com " },
            "owner-1");

        Assert.NotNull(createdId);
        Assert.Equal("assignee-1", fixture.DbContext.Tasks.Single().AssigneeId);
        var editForm = await service.GetForEditAsync(createdId.Value, "owner-1");
        Assert.Equal("persona@example.com", editForm?.AssigneeEmail);
    }

    [Fact]
    public async Task CreateAsync_RejectsEmailThatIsNotRegistered()
    {
        using var fixture = new ServiceTestFixture();
        var project = new Project { Name = "Propio", OwnerId = "owner-1" };
        fixture.DbContext.Projects.Add(project);
        await fixture.DbContext.SaveChangesAsync();
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        var createdId = await service.CreateAsync(
            new TaskFormDto { ProjectId = project.Id, Title = "Inválida", AssigneeEmail = "nadie@example.com" },
            "owner-1");

        Assert.Null(createdId);
        Assert.Empty(fixture.DbContext.Tasks);
    }

    [Fact]
    public async Task UpdateStatusAsync_KeepsOriginalCompletionDateUntilTaskIsReopened()
    {
        using var fixture = new ServiceTestFixture();
        var completedAt = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
        var task = new TaskItem { Title = "Terminada", Status = ProjectTaskStatus.Completed, CompletedAtUtc = completedAt };
        fixture.DbContext.Projects.Add(new Project { Name = "Propio", OwnerId = "owner-1", Tasks = [task] });
        await fixture.DbContext.SaveChangesAsync();
        var service = new TaskService(fixture.DbContext, fixture.Mapper);

        await service.UpdateStatusAsync(task.Id, "owner-1", ProjectTaskStatus.Completed);
        Assert.Equal(completedAt, task.CompletedAtUtc);

        await service.UpdateStatusAsync(task.Id, "owner-1", ProjectTaskStatus.InProgress);
        Assert.Null(task.CompletedAtUtc);
    }
}
