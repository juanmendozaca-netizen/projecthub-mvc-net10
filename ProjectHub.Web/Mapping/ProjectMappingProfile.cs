using AutoMapper;
using ProjectHub.Web.Models.DTOs.Projects;
using ProjectHub.Web.Models.Entities;

namespace ProjectHub.Web.Mapping;

public class ProjectMappingProfile : Profile
{
    public ProjectMappingProfile()
    {
        CreateMap<Project, ProjectListDto>()
            .ForMember(destination => destination.TaskCount,
                options => options.MapFrom(source => source.Tasks.Count))
            .ForMember(destination => destination.CompletedTaskCount,
                options => options.MapFrom(source => source.Tasks.Count(task => task.Status == ProjectTaskStatus.Completed)))
            .ForMember(destination => destination.ProgressPercentage,
                options => options.MapFrom(source => source.Tasks.Count == 0
                    ? 0
                    : source.Tasks.Count(task => task.Status == ProjectTaskStatus.Completed) * 100 / source.Tasks.Count));

        CreateMap<Project, ProjectFormDto>();

        CreateMap<ProjectFormDto, Project>()
            .ForMember(destination => destination.Id, options => options.Ignore())
            .ForMember(destination => destination.OwnerId, options => options.Ignore())
            .ForMember(destination => destination.Owner, options => options.Ignore())
            .ForMember(destination => destination.CreatedAtUtc, options => options.Ignore())
            .ForMember(destination => destination.Tasks, options => options.Ignore());
    }
}
