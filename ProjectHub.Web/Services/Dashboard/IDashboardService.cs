using ProjectHub.Web.Models.DTOs.Dashboard;

namespace ProjectHub.Web.Services.Dashboard;

public interface IDashboardService
{
    Task<DashboardDto> GetForOwnerAsync(string ownerId, CancellationToken cancellationToken = default);
}
