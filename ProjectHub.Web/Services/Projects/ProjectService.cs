using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.DTOs.Projects;
using ProjectHub.Web.Models.Entities;
using AutoMapperConfigurationProvider = AutoMapper.IConfigurationProvider;

namespace ProjectHub.Web.Services.Projects;

public class ProjectService : IProjectService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly AutoMapperConfigurationProvider _mapperConfiguration;
    private readonly IMapper _mapper;

    public ProjectService(ApplicationDbContext dbContext, IMapper mapper, AutoMapperConfigurationProvider mapperConfiguration)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _mapperConfiguration = mapperConfiguration;
    }

    public async Task<IReadOnlyList<ProjectListDto>> GetAllAsync(
        string ownerId,
        string? searchTerm,
        ProjectStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Projects
            .AsNoTracking()
            .Where(project => project.OwnerId == ownerId);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var normalizedSearchTerm = searchTerm.Trim();
            query = query.Where(project => project.Name.Contains(normalizedSearchTerm));
        }

        if (status.HasValue)
        {
            query = query.Where(project => project.Status == status.Value);
        }

        return await query
            .OrderByDescending(project => project.CreatedAtUtc)
            .ProjectTo<ProjectListDto>(_mapperConfiguration)
            .ToListAsync(cancellationToken);
    }

    public Task<ProjectListDto?> GetByIdAsync(
        int projectId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId && project.OwnerId == ownerId)
            .ProjectTo<ProjectListDto>(_mapperConfiguration)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public Task<ProjectFormDto?> GetForEditAsync(
        int projectId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId && project.OwnerId == ownerId)
            .ProjectTo<ProjectFormDto>(_mapperConfiguration)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<int> CreateAsync(
        ProjectFormDto model,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var project = _mapper.Map<Project>(model);
        project.OwnerId = ownerId;

        _dbContext.Projects.Add(project);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return project.Id;
    }

    public async Task<bool> UpdateAsync(
        int projectId,
        ProjectFormDto model,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .SingleOrDefaultAsync(project => project.Id == projectId && project.OwnerId == ownerId, cancellationToken);

        if (project is null)
        {
            return false;
        }

        _mapper.Map(model, project);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(
        int projectId,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var project = await _dbContext.Projects
            .SingleOrDefaultAsync(project => project.Id == projectId && project.OwnerId == ownerId, cancellationToken);

        if (project is null)
        {
            return false;
        }

        _dbContext.Projects.Remove(project);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
