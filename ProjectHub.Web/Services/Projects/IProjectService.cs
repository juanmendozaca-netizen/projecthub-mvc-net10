using ProjectHub.Web.Models.DTOs.Projects;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Services.Projects;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectListDto>> GetAllAsync(
        string ownerId,
        string? searchTerm,
        ProjectStatus? status,
        CancellationToken cancellationToken = default);

    Task<ProjectListDto?> GetByIdAsync(int projectId, string ownerId, CancellationToken cancellationToken = default);

    Task<ProjectFormDto?> GetForEditAsync(int projectId, string ownerId, CancellationToken cancellationToken = default);

    Task<int> CreateAsync(ProjectFormDto model, string ownerId, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(int projectId, ProjectFormDto model, string ownerId, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int projectId, string ownerId, CancellationToken cancellationToken = default);
}
