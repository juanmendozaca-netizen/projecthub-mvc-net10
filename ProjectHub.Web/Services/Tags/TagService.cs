using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.DTOs.Tags;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Services.Tags;

public class TagService : ITagService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IMapper _mapper;

    public TagService(ApplicationDbContext dbContext, IMapper mapper)
    {
        _dbContext = dbContext;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<TagListDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Tags
            .AsNoTracking()
            .Where(tag => tag.OwnerId == ownerId)
            .OrderBy(tag => tag.Name)
            .ProjectTo<TagListDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);
    }

    public Task<TagFormDto?> GetForEditAsync(int tagId, string ownerId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Tags
            .AsNoTracking()
            .Where(tag => tag.Id == tagId && tag.OwnerId == ownerId)
            .ProjectTo<TagFormDto>(_mapper.ConfigurationProvider)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<TagSaveResult> CreateAsync(
        TagFormDto model,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var name = model.Name.Trim();
        if (await _dbContext.Tags.AnyAsync(tag => tag.OwnerId == ownerId && tag.Name == name, cancellationToken))
        {
            return TagSaveResult.DuplicateName;
        }

        var tag = _mapper.Map<Tag>(model);
        tag.Name = name;
        tag.OwnerId = ownerId;
        _dbContext.Tags.Add(tag);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return TagSaveResult.Succeeded;
    }

    public async Task<TagSaveResult> UpdateAsync(
        int tagId,
        TagFormDto model,
        string ownerId,
        CancellationToken cancellationToken = default)
    {
        var tag = await _dbContext.Tags
            .SingleOrDefaultAsync(tag => tag.Id == tagId && tag.OwnerId == ownerId, cancellationToken);
        if (tag is null)
        {
            return TagSaveResult.NotFound;
        }

        var name = model.Name.Trim();
        if (await _dbContext.Tags.AnyAsync(
            other => other.OwnerId == ownerId && other.Id != tagId && other.Name == name,
            cancellationToken))
        {
            return TagSaveResult.DuplicateName;
        }

        tag.Name = name;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return TagSaveResult.Succeeded;
    }

    public async Task<bool> DeleteAsync(int tagId, string ownerId, CancellationToken cancellationToken = default)
    {
        var tag = await _dbContext.Tags
            .SingleOrDefaultAsync(tag => tag.Id == tagId && tag.OwnerId == ownerId, cancellationToken);
        if (tag is null)
        {
            return false;
        }

        _dbContext.Tags.Remove(tag);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
