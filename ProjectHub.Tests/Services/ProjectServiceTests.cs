using AutoMapper;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Models.DTOs.Projects;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Services.Projects;
using Xunit;

namespace ProjectHub.Tests.Services;

public class ProjectServiceTests
{
    [Fact]
    public async Task GetAllAsync_OnlyReturnsProjectsOwnedByUserAndAppliesFilters()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.AddRange(
            new Project { Name = "Alpha propio", OwnerId = "owner-1", Status = ProjectStatus.Active },
            new Project { Name = "Beta propio", OwnerId = "owner-1", Status = ProjectStatus.Completed },
            new Project { Name = "Alpha ajeno", OwnerId = "owner-2", Status = ProjectStatus.Active });
        await fixture.DbContext.SaveChangesAsync();
        var service = new ProjectService(fixture.DbContext, fixture.Mapper, fixture.Mapper.ConfigurationProvider);

        var projects = await service.GetAllAsync("owner-1", " Alpha ", ProjectStatus.Active);

        var project = Assert.Single(projects);
        Assert.Equal("Alpha propio", project.Name);
    }

    [Fact]
    public async Task CreateAsync_UsesAuthenticatedOwnerInsteadOfDtoOwner()
    {
        using var fixture = new ServiceTestFixture();
        var service = new ProjectService(fixture.DbContext, fixture.Mapper, fixture.Mapper.ConfigurationProvider);

        var id = await service.CreateAsync(
            new ProjectFormDto { Name = "Nuevo", Status = ProjectStatus.Active },
            "owner-1");

        var created = await fixture.DbContext.Projects.FindAsync(id);
        Assert.NotNull(created);
        Assert.Equal("owner-1", created.OwnerId);
    }

    [Fact]
    public async Task UpdateAndDeleteAsync_DenyUsersWhoDoNotOwnProject()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Projects.Add(new Project { Name = "Privado", OwnerId = "owner-1" });
        await fixture.DbContext.SaveChangesAsync();
        var projectId = fixture.DbContext.Projects.Single().Id;
        var service = new ProjectService(fixture.DbContext, fixture.Mapper, fixture.Mapper.ConfigurationProvider);

        var updated = await service.UpdateAsync(projectId, new ProjectFormDto { Name = "Manipulado" }, "owner-2");
        var deleted = await service.DeleteAsync(projectId, "owner-2");

        Assert.False(updated);
        Assert.False(deleted);
        Assert.Equal("Privado", (await fixture.DbContext.Projects.SingleAsync()).Name);
    }
}
