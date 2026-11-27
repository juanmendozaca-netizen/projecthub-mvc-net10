using ProjectHub.Web.Models.DTOs.Administration;

namespace ProjectHub.Web.Services.Administration;

public interface IAdministrationService
{
    Task<IReadOnlyList<AdminUserRowDto>> GetUsersAsync(CancellationToken cancellationToken = default);

    Task<bool> UpdateUserRoleAsync(
        string actingAdministratorId,
        UpdateUserRoleDto model,
        CancellationToken cancellationToken = default);
}
