using ProjectHub.Web.Models.DTOs.Tags;

namespace ProjectHub.Web.Services.Tags;

public interface ITagService
{
    Task<IReadOnlyList<TagListDto>> GetAllAsync(string ownerId, CancellationToken cancellationToken = default);

    Task<TagFormDto?> GetForEditAsync(int tagId, string ownerId, CancellationToken cancellationToken = default);

    Task<TagSaveResult> CreateAsync(TagFormDto model, string ownerId, CancellationToken cancellationToken = default);

    Task<TagSaveResult> UpdateAsync(int tagId, TagFormDto model, string ownerId, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int tagId, string ownerId, CancellationToken cancellationToken = default);
}
