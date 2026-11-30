using ProjectHub.Web.Models.DTOs.Tasks;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Services.Tasks;

public interface ITaskService
{
    Task<IReadOnlyList<TaskListDto>> GetForOwnerAsync(
        string ownerId,
        int? projectId,
        int? tagId,
        ProjectTaskStatus? status,
        TaskPriority? priority,
        string? searchTerm,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TaskListDto>> GetAssignedToUserAsync(
        string userId,
        ProjectTaskStatus? status,
        CancellationToken cancellationToken = default);

    Task<TaskListDto?> GetByIdAsync(int taskId, string userId, CancellationToken cancellationToken = default);

    Task<TaskFormDto?> GetForEditAsync(int taskId, string ownerId, CancellationToken cancellationToken = default);

    Task<TaskFormOptionsDto> GetFormOptionsAsync(string ownerId, CancellationToken cancellationToken = default);

    Task<bool> AssigneeExistsAsync(string assigneeEmail, CancellationToken cancellationToken = default);

    Task<int?> CreateAsync(TaskFormDto model, string ownerId, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(int taskId, TaskFormDto model, string ownerId, CancellationToken cancellationToken = default);

    Task<bool> UpdateStatusAsync(
        int taskId,
        string userId,
        ProjectTaskStatus status,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int taskId, string ownerId, CancellationToken cancellationToken = default);
}
