using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.DTOs.Tasks;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Services.Tasks;

public class TaskService : ITaskService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IMapper _mapper;

    public TaskService(ApplicationDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<TaskListDto>> GetForOwnerAsync(
        string ownerId,
        int? projectId,
        int? tagId,
        ProjectTaskStatus? status,
        TaskPriority? priority,
        string? searchTerm,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.Project.OwnerId == ownerId);

        if (projectId.HasValue)
        {
            query = query.Where(task => task.ProjectId == projectId.Value);
        }

        if (tagId.HasValue)
        {
            query = query.Where(task => task.TaskTags.Any(taskTag =>
                taskTag.TagId == tagId.Value && taskTag.Tag.OwnerId == ownerId));
        }

        if (status.HasValue)
        {
            query = query.Where(task => task.Status == status.Value);
        }

        if (priority.HasValue)
        {
            query = query.Where(task => task.Priority == priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var normalizedSearchTerm = searchTerm.Trim();
            query = query.Where(task => task.Title.Contains(normalizedSearchTerm)
                || task.Project.Name.Contains(normalizedSearchTerm));
        }

        return await query
            .OrderBy(task => task.DueDate)
            .ThenByDescending(task => task.CreatedAtUtc)
            .ProjectTo<TaskListDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskListDto>> GetAssignedToUserAsync(
        string userId,
        ProjectTaskStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.AssigneeId == userId);

        if (status.HasValue)
        {
            query = query.Where(task => task.Status == status.Value);
        }

        return await query
            .OrderBy(task => task.DueDate)
            .ThenByDescending(task => task.CreatedAtUtc)
            .ProjectTo<TaskListDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);
    }

    public Task<TaskListDto?> GetByIdAsync(
        int taskId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.Id == taskId
                && (task.Project.OwnerId == userId || task.AssigneeId == userId))
            .ProjectTo<TaskListDto>(_mapper.ConfigurationProvider)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<TaskFormDto?> GetForEditAsync(
        int taskId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Tasks
            .AsNoTracking()
            .Where(task => task.Id == taskId && task.Project.OwnerId == ownerId)
            .ProjectTo<TaskFormDto>(_mapper.ConfigurationProvider)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<TaskFormOptionsDto> GetFormOptionsAsync(
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var projects = await _dbContext.Projects
            .AsNoTracking()
            .Where(project => project.OwnerId == ownerId)
            .OrderBy(project => project.Name)
            .Select(project => new SelectOptionDto
            {
                Value = project.Id.ToString(),
                Text = project.Name
            })
            .ToListAsync(cancellationToken);

        var tags = await _dbContext.Tags
            .AsNoTracking()
            .Where(tag => tag.OwnerId == ownerId)
            .OrderBy(tag => tag.Name)
            .Select(tag => new SelectOptionDto
            {
                Value = tag.Id.ToString(),
                Text = tag.Name
            })
            .ToListAsync(cancellationToken);

        return new TaskFormOptionsDto { Projects = projects, Tags = tags };
    }

    public async Task<bool> AssigneeExistsAsync(string assigneeEmail, CancellationToken cancellationToken = default)
    {
        return await FindUserIdByEmailAsync(assigneeEmail, cancellationToken) is not null;
    }

    public async Task<int?> CreateAsync(
        TaskFormDto model,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await HasValidReferencesAsync(model, ownerId, cancellationToken))
        {
            return null;
        }

        var (assigneeFound, assigneeId) = await ResolveAssigneeAsync(model.AssigneeEmail, cancellationToken);
        if (!assigneeFound)
        {
            return null;
        }

        var task = _mapper.Map<TaskItem>(model);
        task.AssigneeId = assigneeId;
        task.CompletedAtUtc = task.Status == ProjectTaskStatus.Completed ? DateTimeOffset.UtcNow : null;
        task.TaskTags = BuildTaskTags(model.SelectedTagIds ?? []);

        _dbContext.Tasks.Add(task);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return task.Id;
    }

    public async Task<bool> UpdateAsync(
        int taskId,
        TaskFormDto model,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        if (!await HasValidReferencesAsync(model, ownerId, cancellationToken))
        {
            return false;
        }

        var task = await _dbContext.Tasks
            .Include(task => task.TaskTags)
            .SingleOrDefaultAsync(task => task.Id == taskId && task.Project.OwnerId == ownerId, cancellationToken);

        if (task is null)
        {
            return false;
        }

        var (assigneeFound, assigneeId) = await ResolveAssigneeAsync(model.AssigneeEmail, cancellationToken);
        if (!assigneeFound)
        {
            return false;
        }

        _mapper.Map(model, task);
        task.AssigneeId = assigneeId;
        task.CompletedAtUtc = task.Status == ProjectTaskStatus.Completed
            ? task.CompletedAtUtc ?? DateTimeOffset.UtcNow
            : null;
        var selectedTagIds = (model.SelectedTagIds ?? []).ToHashSet();
        var removedTaskTags = task.TaskTags
            .Where(taskTag => !selectedTagIds.Contains(taskTag.TagId))
            .ToList();
        _dbContext.TaskTags.RemoveRange(removedTaskTags);
        foreach (var taskTag in removedTaskTags)
        {
            task.TaskTags.Remove(taskTag);
        }

        var existingTagIds = task.TaskTags.Select(taskTag => taskTag.TagId).ToHashSet();
        foreach (var tagId in selectedTagIds.Where(tagId => !existingTagIds.Contains(tagId)))
        {
            task.TaskTags.Add(new TaskTag { TaskId = task.Id, TagId = tagId });
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateStatusAsync(
        int taskId,
        string userId,
        ProjectTaskStatus status,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(status))
        {
            return false;
        }

        var task = await _dbContext.Tasks
            .Include(task => task.Project)
            .SingleOrDefaultAsync(task => task.Id == taskId
                && (task.Project.OwnerId == userId || task.AssigneeId == userId), cancellationToken);

        if (task is null)
        {
            return false;
        }

        task.Status = status;
        task.CompletedAtUtc = status == ProjectTaskStatus.Completed
            ? task.CompletedAtUtc ?? DateTimeOffset.UtcNow
            : null;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(
        int taskId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var task = await _dbContext.Tasks
            .SingleOrDefaultAsync(task => task.Id == taskId && task.Project.OwnerId == ownerId, cancellationToken);

        if (task is null)
        {
            return false;
        }

        _dbContext.Tasks.Remove(task);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<bool> HasValidReferencesAsync(
        TaskFormDto model,
        string ownerId,
        CancellationToken cancellationToken)
    {
        var ownsProject = await _dbContext.Projects
            .AnyAsync(project => project.Id == model.ProjectId && project.OwnerId == ownerId, cancellationToken);

        if (!ownsProject)
        {
            return false;
        }

        var selectedTagIds = (model.SelectedTagIds ?? []).Distinct().ToArray();
        if (selectedTagIds.Length == 0)
        {
            return true;
        }

        var ownedTagCount = await _dbContext.Tags
            .CountAsync(tag => tag.OwnerId == ownerId && selectedTagIds.Contains(tag.Id), cancellationToken);
        return ownedTagCount == selectedTagIds.Length;
    }

    private static List<TaskTag> BuildTaskTags(IEnumerable<int> selectedTagIds)
    {
        return selectedTagIds
            .Distinct()
            .Select(tagId => new TaskTag { TagId = tagId })
            .ToList();
    }

    // Un correo vacío significa "sin asignar"; uno escrito debe pertenecer a un usuario registrado.
    private async Task<(bool Found, string? UserId)> ResolveAssigneeAsync(
        string? assigneeEmail,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(assigneeEmail))
        {
            return (true, null);
        }

        var userId = await FindUserIdByEmailAsync(assigneeEmail, cancellationToken);
        return (userId is not null, userId);
    }

    private Task<string?> FindUserIdByEmailAsync(string email, CancellationToken cancellationToken)
    {
        // Misma normalización que usa Identity por defecto (UpperInvariantLookupNormalizer).
        var normalizedEmail = email.Trim().Normalize().ToUpperInvariant();
        return _dbContext.Users
            .AsNoTracking()
            .Where(user => user.NormalizedEmail == normalizedEmail)
            .Select(user => (string?)user.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
