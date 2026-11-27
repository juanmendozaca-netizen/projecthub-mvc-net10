using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace ProjectHub.Web.Security;

public static class IdentityRoleSeeder
{
    private static readonly string[] RequiredRoles =
    [
        ApplicationRoles.Administrator,
        ApplicationRoles.User
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var roleName in RequiredRoles)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (result.Succeeded || await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var errors = string.Join(", ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
            throw new InvalidOperationException($"No se pudo crear el rol '{roleName}': {errors}");
        }
    }
}
