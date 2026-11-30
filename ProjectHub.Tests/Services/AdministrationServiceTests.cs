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

public class AdministrationServiceTests
{
    [Fact]
    public async Task UpdateUserRoleAsync_RollsBackRemovalWhenAddingRequestedRoleFails()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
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

        var administratorRole = new IdentityRole(ApplicationRoles.Administrator);
        var userRole = new IdentityRole(ApplicationRoles.User);
        await roleManager.CreateAsync(administratorRole);
        await roleManager.CreateAsync(userRole);
        var target = new IdentityUser { UserName = "target@example.com", Email = "target@example.com" };
        var actingAdministrator = new IdentityUser { UserName = "admin@example.com", Email = "admin@example.com" };
        await userManager.CreateAsync(target);
        await userManager.CreateAsync(actingAdministrator);
        await userManager.AddToRoleAsync(target, ApplicationRoles.Administrator);
        await userManager.AddToRoleAsync(actingAdministrator, ApplicationRoles.Administrator);

        var failingUserManager = new FailingAddRoleUserManager(userStore);
        var service = new AdministrationService(dbContext, failingUserManager, NullLogger<AdministrationService>.Instance);
        var updated = await service.UpdateUserRoleAsync(
            actingAdministrator.Id,
            new UpdateUserRoleDto { UserId = target.Id, Role = ApplicationRoles.User });

        Assert.False(updated);
        Assert.True(await failingUserManager.IsInRoleAsync(target, ApplicationRoles.Administrator));
        Assert.False(await failingUserManager.IsInRoleAsync(target, ApplicationRoles.User));
    }

    private sealed class FailingAddRoleUserManager : UserManager<IdentityUser>
    {
        public FailingAddRoleUserManager(IUserStore<IdentityUser> store)
            : base(
                store,
                Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
                new PasswordHasher<IdentityUser>(),
                Array.Empty<IUserValidator<IdentityUser>>(),
                Array.Empty<IPasswordValidator<IdentityUser>>(),
                new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(),
                new ServiceCollection().BuildServiceProvider(),
                NullLogger<UserManager<IdentityUser>>.Instance)
        {
        }

        public override Task<IdentityResult> AddToRoleAsync(IdentityUser user, string role)
        {
            return role == ApplicationRoles.User
                ? Task.FromResult(IdentityResult.Failed(new IdentityError { Description = "Fallo intencional de la prueba." }))
                : base.AddToRoleAsync(user, role);
        }
    }
}
