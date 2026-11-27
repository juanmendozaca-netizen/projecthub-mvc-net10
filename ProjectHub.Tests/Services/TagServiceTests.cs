using ProjectHub.Web.Models.DTOs.Tags;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Services.Tags;
using Xunit;

namespace ProjectHub.Tests.Services;

public class TagServiceTests
{
    [Fact]
    public async Task GetAllAsync_OnlyReturnsTagsOwnedByUser()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Tags.AddRange(
            new Tag { Name = "Backend", OwnerId = "owner-1" },
            new Tag { Name = "Frontend", OwnerId = "owner-2" });
        await fixture.DbContext.SaveChangesAsync();
        var service = new TagService(fixture.DbContext, fixture.Mapper);

        var tags = await service.GetAllAsync("owner-1");

        var tag = Assert.Single(tags);
        Assert.Equal("Backend", tag.Name);
    }

    [Fact]
    public async Task CreateAsync_TrimsNameAndRejectsDuplicateForSameOwner()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Tags.Add(new Tag { Name = "Backend", OwnerId = "owner-1" });
        await fixture.DbContext.SaveChangesAsync();
        var service = new TagService(fixture.DbContext, fixture.Mapper);

        var duplicate = await service.CreateAsync(new TagFormDto { Name = " Backend " }, "owner-1");
        var sameNameForAnotherOwner = await service.CreateAsync(new TagFormDto { Name = "Backend" }, "owner-2");

        Assert.Equal(TagSaveResult.DuplicateName, duplicate);
        Assert.Equal(TagSaveResult.Succeeded, sameNameForAnotherOwner);
        Assert.Equal(2, fixture.DbContext.Tags.Count());
        Assert.DoesNotContain(fixture.DbContext.Tags, tag => tag.Name == " Backend ");
    }

    [Fact]
    public async Task UpdateAndDeleteAsync_DenyAccessToAnotherOwnersTag()
    {
        using var fixture = new ServiceTestFixture();
        fixture.DbContext.Tags.Add(new Tag { Name = "Private", OwnerId = "owner-1" });
        await fixture.DbContext.SaveChangesAsync();
        var tagId = fixture.DbContext.Tags.Single().Id;
        var service = new TagService(fixture.DbContext, fixture.Mapper);

        var updated = await service.UpdateAsync(tagId, new TagFormDto { Name = "Changed" }, "owner-2");
        var deleted = await service.DeleteAsync(tagId, "owner-2");

        Assert.Equal(TagSaveResult.NotFound, updated);
        Assert.False(deleted);
        Assert.Equal("Private", (await fixture.DbContext.Tags.SingleAsync()).Name);
    }
}
