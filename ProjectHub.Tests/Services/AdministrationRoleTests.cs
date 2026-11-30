using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.DTOs.Administration;
using ProjectHub.Web.Security;
using ProjectHub.Web.Services.Administration;
using Xunit;

namespace ProjectHub.Tests.Services;

public class AdministrationRoleTests
{
    [Fact]
    public async Task UpdateUserRoleAsync_DoesNotRemoveLastAdministrator()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var dbContext = new ApplicationDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var roleStore = new RoleStore<IdentityRole, ApplicationDbContext>(dbContext);
        var roleManager = new RoleManager<IdentityRole>(
            roleStore,
            Array.Empty<IRoleValidator<IdentityRole>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            NullLogger<RoleManager<IdentityRole>>.Instance);
        var userStore = new UserStore<IdentityUser, IdentityRole, ApplicationDbContext>(dbContext);
        var userManager = new UserManager<IdentityUser>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<IdentityUser>(),
            Array.Empty<IUserValidator<IdentityUser>>(),
            Array.Empty<IPasswordValidator<IdentityUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            new ServiceCollection().BuildServiceProvider(),
            NullLogger<UserManager<IdentityUser>>.Instance);

        await roleManager.CreateAsync(new IdentityRole(ApplicationRoles.Administrator));
        await roleManager.CreateAsync(new IdentityRole(ApplicationRoles.User));
        var administrator = new IdentityUser { UserName = "admin@example.com", Email = "admin@example.com" };
        await userManager.CreateAsync(administrator);
        await userManager.AddToRoleAsync(administrator, ApplicationRoles.Administrator);
        var service = new AdministrationService(dbContext, userManager, NullLogger<AdministrationService>.Instance);

        var updated = await service.UpdateUserRoleAsync(
            "another-admin",
            new UpdateUserRoleDto { UserId = administrator.Id, Role = ApplicationRoles.User });

        Assert.False(updated);
        Assert.True(await userManager.IsInRoleAsync(administrator, ApplicationRoles.Administrator));
        Assert.False(await userManager.IsInRoleAsync(administrator, ApplicationRoles.User));
    }
}
