using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectHub.Web.Data;
using Xunit;

namespace ProjectHub.Tests.Services;

public class IdentityProfileTests
{
    [Fact]
    public async Task ChangePasswordAsync_RequiresCurrentPasswordAndStoresNewPassword()
    {
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
        services.AddIdentityCore<IdentityUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = new IdentityUser { UserName = "user@example.com", Email = "user@example.com" };
        var created = await userManager.CreateAsync(user, "Current123!");
        Assert.True(created.Succeeded);

        var rejected = await userManager.ChangePasswordAsync(user, "Wrong123!", "NewPassword123!");
        var changed = await userManager.ChangePasswordAsync(user, "Current123!", "NewPassword123!");

        Assert.False(rejected.Succeeded);
        Assert.True(changed.Succeeded);
        Assert.True(await userManager.CheckPasswordAsync(user, "NewPassword123!"));
        Assert.False(await userManager.CheckPasswordAsync(user, "Current123!"));
    }
}
