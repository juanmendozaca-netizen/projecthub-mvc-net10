using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProjectHub.Web.Data;
using ProjectHub.Web.Models.Entities;
using ProjectHub.Web.Security;
using Xunit;

namespace ProjectHub.Tests.EndToEnd;

public class TasksAndRolesEndToEndTests
{
    private const string Password = "StrongPass123!";

    [Fact]
    public async Task TaskForm_DoesNotRequireTagsNorExposeRegisteredUsers()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var otherClient = await CreateRegisteredClientAsync(factory, "hidden-user@example.com");
        using var ownerClient = await CreateRegisteredClientAsync(factory, "task-owner@example.com");
        await CreateProjectAsync(ownerClient);

        var html = await ownerClient.GetStringAsync("/Tasks/Create");

        var tagSelect = Regex.Match(html, "<select[^>]*name=\"SelectedTagIds\"[^>]*>");
        Assert.True(tagSelect.Success);
        // Con este atributo el navegador impedía guardar tareas sin etiquetas.
        Assert.DoesNotContain("data-val-required", tagSelect.Value);
        Assert.Contains("name=\"AssigneeEmail\"", html);
        Assert.DoesNotContain("hidden-user@example.com", html);
    }

    [Fact]
    public async Task UpdateStatus_RejectsMissingOrInvalidStatusWithoutChangingTask()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = await CreateRegisteredClientAsync(factory, "status-owner@example.com");
        await CreateProjectAsync(client);

        int taskId;
        using (var scope = factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var task = new TaskItem
            {
                Title = "En curso",
                Status = ProjectTaskStatus.InProgress,
                ProjectId = (await dbContext.Projects.SingleAsync()).Id
            };
            dbContext.Tasks.Add(task);
            await dbContext.SaveChangesAsync();
            taskId = task.Id;
        }

        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Profile");
        var path = $"/Tasks/UpdateStatus/{taskId}";
        using var missing = await client.PostAsync(path, EndToEndHttpTestHelpers.CreateForm(token));
        using var text = await client.PostAsync(path, EndToEndHttpTestHelpers.CreateForm(token, ("status", "basura")));
        using var outOfRange = await client.PostAsync(path, EndToEndHttpTestHelpers.CreateForm(token, ("status", "999")));

        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, text.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, outOfRange.StatusCode);

        using var verificationScope = factory.Services.CreateScope();
        var saved = await verificationScope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .Tasks.SingleAsync(item => item.Id == taskId);
        Assert.Equal(ProjectTaskStatus.InProgress, saved.Status);
    }

    [Fact]
    public async Task DemotedAdministrator_LosesAccessImmediatelyAndCannotRestoreRole()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var firstAdmin = await CreateRegisteredClientAsync(factory, "first-admin@example.com");
        using var secondAdmin = await CreateRegisteredClientAsync(factory, "second-admin@example.com");
        var firstId = await MakeAdministratorAsync(factory, "first-admin@example.com");
        var secondId = await MakeAdministratorAsync(factory, "second-admin@example.com");
        await SignInAsync(firstAdmin, "first-admin@example.com");
        await SignInAsync(secondAdmin, "second-admin@example.com");
        // El segundo administrador ya tiene la página (y su token) abierta antes de perder el rol.
        var staleToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(secondAdmin, "/Administration/Users");

        // Guardar el mismo rol no debe cerrar la sesión.
        await UpdateRoleAsync(firstAdmin, secondId, ApplicationRoles.Administrator);
        using var stillAllowed = await secondAdmin.GetAsync("/Administration/Users");
        Assert.Equal(HttpStatusCode.OK, stillAllowed.StatusCode);

        await UpdateRoleAsync(firstAdmin, secondId, ApplicationRoles.User);

        using var restore = await secondAdmin.PostAsync("/Administration/UpdateRole", EndToEndHttpTestHelpers.CreateForm(
            staleToken, ("UserId", secondId), ("Role", ApplicationRoles.Administrator)));
        Assert.Equal(HttpStatusCode.Redirect, restore.StatusCode);
        Assert.Contains("/Account/Login", restore.Headers.Location?.OriginalString);

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var demoted = await userManager.FindByIdAsync(secondId);
        Assert.NotNull(demoted);
        Assert.False(await userManager.IsInRoleAsync(demoted, ApplicationRoles.Administrator));

        // Quien hizo el cambio conserva su sesión.
        using var actingAdmin = await firstAdmin.GetAsync("/Administration/Users");
        Assert.Equal(HttpStatusCode.OK, actingAdmin.StatusCode);
        Assert.NotEqual(firstId, secondId);
    }

    private static async Task<HttpClient> CreateRegisteredClientAsync(ProjectHubWebApplicationFactory factory, string email)
    {
        var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Register");
        using var response = await client.PostAsync("/Account/Register", EndToEndHttpTestHelpers.CreateForm(
            token, ("Email", email), ("Password", Password), ("ConfirmPassword", Password)));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    // Cierra la sesión actual e inicia otra para que la cookie incluya el rol recién asignado.
    private static async Task SignInAsync(HttpClient client, string email)
    {
        var logoutToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Profile");
        using var logout = await client.PostAsync("/Account/Logout", EndToEndHttpTestHelpers.CreateForm(logoutToken));
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Login");
        using var response = await client.PostAsync("/Account/Login", EndToEndHttpTestHelpers.CreateForm(
            token, ("Email", email), ("Password", Password)));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task<string> MakeAdministratorAsync(ProjectHubWebApplicationFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True((await userManager.RemoveFromRoleAsync(user, ApplicationRoles.User)).Succeeded);
        Assert.True((await userManager.AddToRoleAsync(user, ApplicationRoles.Administrator)).Succeeded);
        return user.Id;
    }

    private static async Task UpdateRoleAsync(HttpClient administrator, string userId, string role)
    {
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(administrator, "/Administration/Users");
        using var response = await administrator.PostAsync("/Administration/UpdateRole", EndToEndHttpTestHelpers.CreateForm(
            token, ("UserId", userId), ("Role", role)));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task CreateProjectAsync(HttpClient client)
    {
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Projects/Create");
        using var response = await client.PostAsync("/Projects/Create", EndToEndHttpTestHelpers.CreateForm(
            token, ("Name", "Proyecto de prueba"), ("StartDate", "2026-01-01"), ("Status", "0")));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}
