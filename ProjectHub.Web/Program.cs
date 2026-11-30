using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ProjectHub.Web.Data;
using ProjectHub.Web.Security;
using ProjectHub.Web.Services.Projects;
using ProjectHub.Web.Services.Tasks;
using ProjectHub.Web.Services.Tags;
using ProjectHub.Web.Services.Dashboard;
using ProjectHub.Web.Services.Administration;
using ProjectHub.Web.Time;

var builder = WebApplication.CreateBuilder(args);

AppClock.Configure(builder.Configuration["App:TimeZone"]);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException(
        "Falta la cadena de conexión 'DefaultConnection'. Defínela con User Secrets en local " +
        "o con la variable de entorno ConnectionStrings__DefaultConnection.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString, sqlServer => sqlServer.EnableRetryOnFailure(
        maxRetryCount: 3,
        maxRetryDelay: TimeSpan.FromSeconds(5),
        errorNumbersToAdd: null)));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        PasswordRules.Apply(options.Password);
    })
    .AddErrorDescriber<SpanishIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();
// Comprueba el sello de seguridad en cada solicitud (por defecto, cada 30 minutos),
// para que una sesión revocada deje de funcionar de inmediato.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});
builder.Services.AddAutoMapper(configuration =>
{
    var licenseKey = builder.Configuration["AutoMapper:LicenseKey"];
    if (!string.IsNullOrWhiteSpace(licenseKey))
    {
        configuration.LicenseKey = licenseKey;
    }
}, typeof(Program).Assembly);
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<ITagService, TagService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddControllersWithViews(options =>
{
    // Mensajes en español para los errores que genera MVC al leer los formularios.
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "Este campo es obligatorio.");
    messages.SetMissingBindRequiredValueAccessor(_ => "Falta un campo obligatorio.");
    messages.SetMissingKeyOrValueAccessor(() => "Este campo es obligatorio.");
    messages.SetAttemptedValueIsInvalidAccessor((_, _) => "El valor introducido no es válido.");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "El valor introducido no es válido.");
    messages.SetUnknownValueIsInvalidAccessor(_ => "El valor introducido no es válido.");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor introducido no es válido.");
    messages.SetValueIsInvalidAccessor(_ => "El valor introducido no es válido.");
    messages.SetValueMustBeANumberAccessor(_ => "Introduce un número válido.");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "Introduce un número válido.");
});
builder.Services.AddRequestLimits();
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

var app = builder.Build();

try
{
    await IdentityRoleSeeder.SeedAsync(app.Services);
}
catch (Exception exception)
{
    app.Logger.LogCritical(
        exception,
        "No se pudo iniciar ProjectHub porque falló el acceso a la base de datos. Comprueba que SQL Server esté en ejecución, " +
        "revisa la cadena de conexión 'DefaultConnection' y aplica las migraciones con: " +
        "dotnet ef database update --project ProjectHub.Web");
    throw;
}

// Configure the HTTP request pipeline.
app.UseSecurityHeaders(app.Environment.IsDevelopment());
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");
app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program;
