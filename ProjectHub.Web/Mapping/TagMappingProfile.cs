using AutoMapper;
using ProjectHub.Web.Models.DTOs.Tags;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Mapping;

public class TagMappingProfile : Profile
{
    public TagMappingProfile()
    {
        CreateMap<Tag, TagListDto>()
            .ForMember(destination => destination.TaskCount,
                options => options.MapFrom(source => source.TaskTags.Count));

        CreateMap<Tag, TagFormDto>();

        CreateMap<TagFormDto, Tag>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.OwnerId, options => options.Ignore())
            .ForMember(destination => destination.Owner, options => options.Ignore())
            .ForMember(destination => destination.CreatedAtUtc, options => options.Ignore())
            .ForMember(destination => destination.TaskTags, options => options.Ignore());
    }
}
