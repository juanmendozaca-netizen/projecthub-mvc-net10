using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.DTOs.Administration;
using ProjectHub.Web.Security;

namespace ProjectHub.Web.Services.Administration;

public class AdministrationService : IAdministrationService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<IdentityUser> _userManager;

    public AdministrationService(ApplicationDbContext dbContext, UserManager<IdentityUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<IReadOnlyList<AdminUserRowDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken);
        var rows = new List<AdminUserRowDto>(users.Count);

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            rows.Add(new AdminUserRowDto
            {
                Id = user.Id,
                Email = user.Email ?? user.UserName ?? string.Empty,
                Role = roles.FirstOrDefault() ?? "Sin rol"
            });
        }

        return rows;
    }

    public async Task<bool> UpdateUserRoleAsync(
        string actingAdministratorId,
        UpdateUserRoleDto model,
        CancellationToken cancellationToken = default)
    {
        if (model.Role != ApplicationRoles.Administrator && model.Role != ApplicationRoles.User)
        {
            return false;
        }

        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return false;
        }

        var currentRoles = await _userManager.GetRolesAsync(user);
        if (user.Id == actingAdministratorId && currentRoles.Contains(ApplicationRoles.Administrator))
        {
            return false;
        }

        var isRemovingAdministrator = currentRoles.Contains(ApplicationRoles.Administrator)
            && model.Role != ApplicationRoles.Administrator;
        if (isRemovingAdministrator)
        {
            var administratorCount = await _userManager.GetUsersInRoleAsync(ApplicationRoles.Administrator);
            if (administratorCount.Count <= 1)
            {
                return false;
            }
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        var rolesToRemove = currentRoles
            .Where(role => role == ApplicationRoles.Administrator || role == ApplicationRoles.User)
            .ToArray();
        if (rolesToRemove.Length > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, rolesToRemove);
            if (!removeResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }
        }

        var addResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
