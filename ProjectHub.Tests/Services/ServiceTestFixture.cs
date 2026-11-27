using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ProjectHub.Web.Data;
using ProjectHub.Web.Mapping;

namespace ProjectHub.Tests.Services;

public sealed class ServiceTestFixture : IDisposable
{
    public ServiceTestFixture()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"ProjectHubTests-{Guid.NewGuid()}")
            .Options;
        DbContext = new ApplicationDbContext(options);
        Mapper = new MapperConfiguration(configuration =>
        {
            configuration.AddProfile<ProjectMappingProfile>();
            configuration.AddProfile<TagMappingProfile>();
            configuration.AddProfile<TaskMappingProfile>();
        }, NullLoggerFactory.Instance).CreateMapper();
    }

    public ApplicationDbContext DbContext { get; }

    public IMapper Mapper { get; }

    public void Dispose()
    {
        DbContext.Dispose();
    }
}
