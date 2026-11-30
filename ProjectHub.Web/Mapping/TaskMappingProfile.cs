using AutoMapper;
using ProjectHub.Web.Models.DTOs.Tasks;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Mapping;

public class TaskMappingProfile : Profile
{
    public TaskMappingProfile()
    {
        CreateMap<TaskItem, TaskListDto>()
            .ForMember(destination => destination.ProjectName,
                options => options.MapFrom(source => source.Project.Name))
            .ForMember(destination => destination.AssigneeName,
                options => options.MapFrom(source => source.Assignee == null ? null : source.Assignee.UserName))
            .ForMember(destination => destination.TagNames,
                options => options.MapFrom(source => source.TaskTags.Select(taskTag => taskTag.Tag.Name).ToList()));

        CreateMap<TaskItem, TaskFormDto>()
            .ForMember(destination => destination.AssigneeEmail,
                options => options.MapFrom(source => source.Assignee == null ? null : source.Assignee.Email))
            .ForMember(destination => destination.SelectedTagIds,
                options => options.MapFrom(source => source.TaskTags.Select(taskTag => taskTag.TagId).ToList()));

        CreateMap<TaskFormDto, TaskItem>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.Project, options => options.Ignore())
            .ForMember(destination => destination.Assignee, options => options.Ignore())
            .ForMember(destination => destination.AssigneeId, options => options.Ignore())
            .ForMember(destination => destination.TaskTags, options => options.Ignore())
            .ForMember(destination => destination.CreatedAtUtc, options => options.Ignore())
            .ForMember(destination => destination.CompletedAtUtc, options => options.Ignore());
    }
}
