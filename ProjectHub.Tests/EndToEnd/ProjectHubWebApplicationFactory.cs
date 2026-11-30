using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProjectHub.Web.Data;

namespace ProjectHub.Tests.EndToEnd;

public sealed class ProjectHubWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // Program.cs exige una cadena de conexión al arrancar. Este valor ficticio evita depender
        // de los User Secrets del equipo; abajo se reemplaza el proveedor por SQLite en memoria.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=unused;Database=unused");
        builder.ConfigureServices(services =>
        {
            _connection.Open();
            using (var context = CreateContext())
            {
                context.Database.EnsureCreated();
            }

            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.AddDbContext<ApplicationDbContext>(options => ConfigureSqlite(options));
        });
    }

    private void ConfigureSqlite(DbContextOptionsBuilder options)
    {
        options.UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteDateTimeOffsetModelCustomizer>();
    }

    private ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>();
        ConfigureSqlite(options);
        return new ApplicationDbContext(options.Options);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
        }
    }

    // SQLite no puede ordenar por DateTimeOffset (SQL Server sí). Solo en las pruebas
    // se guardan esas fechas como número para que las consultas ordenadas funcionen.
    private sealed class SqliteDateTimeOffsetModelCustomizer(ModelCustomizerDependencies dependencies)
        : RelationalModelCustomizer(dependencies)
    {
        public override void Customize(ModelBuilder modelBuilder, DbContext context)
        {
            base.Customize(modelBuilder, context);

            var properties = modelBuilder.Model.GetEntityTypes()
                .SelectMany(entityType => entityType.GetProperties())
                .Where(property => property.ClrType == typeof(DateTimeOffset)
                    || property.ClrType == typeof(DateTimeOffset?));

            foreach (var property in properties)
            {
                property.SetValueConverter(new DateTimeOffsetToBinaryConverter());
            }
        }
    }
}
