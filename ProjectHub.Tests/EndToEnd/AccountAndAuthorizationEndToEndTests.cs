using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using ProjectHub.Web.Data;
using ProjectHub.Web.Security;
using Xunit;

namespace ProjectHub.Tests.EndToEnd;

public class AccountAndAuthorizationEndToEndTests
{
    [Fact]
    public async Task Register_Login_ProfileAndLogout_WorkOverHttp()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });

        var registerToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Register");
        using var registerResponse = await client.PostAsync("/Account/Register", EndToEndHttpTestHelpers.CreateForm(
            registerToken,
            ("Email", "e2e-user@example.com"),
            ("Password", "StrongPass123!"),
            ("ConfirmPassword", "StrongPass123!")));

        Assert.Equal(HttpStatusCode.Redirect, registerResponse.StatusCode);
        Assert.Contains("/", registerResponse.Headers.Location?.OriginalString);

        using var profileResponse = await client.GetAsync("/Account/Profile");
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        Assert.Contains("e2e-user@example.com", await profileResponse.Content.ReadAsStringAsync());

        var logoutToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Profile");
        using var logoutResponse = await client.PostAsync("/Account/Logout", EndToEndHttpTestHelpers.CreateForm(
            logoutToken,
            ("returnUrl", "/")));
        Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);

        using var afterLogoutResponse = await client.GetAsync("/Account/Profile");
        Assert.Equal(HttpStatusCode.Redirect, afterLogoutResponse.StatusCode);
        Assert.Contains("/Account/Login", afterLogoutResponse.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Administration_RequiresAdministratorRole()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var anonymousClient = factory.CreateClient(new() { AllowAutoRedirect = false });
        using var anonymousResponse = await anonymousClient.GetAsync("/Administration/Users");
        Assert.Equal(HttpStatusCode.Redirect, anonymousResponse.StatusCode);
        Assert.Contains("/Account/Login", anonymousResponse.Headers.Location?.OriginalString);

        using var userClient = factory.CreateClient(new() { AllowAutoRedirect = false });
        await RegisterAndSignInAsync(userClient, "regular-user@example.com");
        using var forbiddenResponse = await userClient.GetAsync("/Administration/Users");
        Assert.Equal(HttpStatusCode.Redirect, forbiddenResponse.StatusCode);
        Assert.Contains("/Account/AccessDenied", forbiddenResponse.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Administrator_CanOpenAdministrationPage()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        await RegisterAndSignInAsync(client, "admin-e2e@example.com");

        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync("admin-e2e@example.com");
        Assert.NotNull(user);
        var result = await userManager.AddToRoleAsync(user, ApplicationRoles.Administrator);
        Assert.True(result.Succeeded);
        await client.PostAsync("/Account/Logout", EndToEndHttpTestHelpers.CreateForm(
            await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Profile"),
            ("returnUrl", "/")));
        await LoginAsync(client, "admin-e2e@example.com");

        using var response = await client.GetAsync("/Administration/Users");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Usuarios y roles", await response.Content.ReadAsStringAsync());
    }

    private static async Task RegisterAndSignInAsync(HttpClient client, string email)
    {
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Register");
        using var response = await client.PostAsync("/Account/Register", EndToEndHttpTestHelpers.CreateForm(
            token,
            ("Email", email),
            ("Password", "StrongPass123!"),
            ("ConfirmPassword", "StrongPass123!")));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static async Task LoginAsync(HttpClient client, string email)
    {
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Login");
        using var response = await client.PostAsync("/Account/Login", EndToEndHttpTestHelpers.CreateForm(
            token,
            ("Email", email),
            ("Password", "StrongPass123!")));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }
}
