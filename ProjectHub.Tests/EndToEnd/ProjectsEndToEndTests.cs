using System.Globalization;
using System.Net;
using Xunit;

namespace ProjectHub.Tests.EndToEnd;

public class ProjectsEndToEndTests
{
    [Fact]
    public async Task Owner_CanCreateEditAndDeleteProjectOverHttp()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        await RegisterAndSignInAsync(client, "project-owner@example.com");

        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var createToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Projects/Create");
        using var createResponse = await client.PostAsync("/Projects/Create", EndToEndHttpTestHelpers.CreateForm(
            createToken,
            ("Name", "Proyecto E2E"),
            ("Description", "Descripción inicial"),
            ("StartDate", startDate),
            ("Status", "0")));

        Assert.Equal(HttpStatusCode.Redirect, createResponse.StatusCode);
        var detailsPath = createResponse.Headers.Location?.OriginalString;
        Assert.NotNull(detailsPath);

        using var detailsResponse = await client.GetAsync(detailsPath);
        Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
        Assert.Contains("Proyecto E2E", await detailsResponse.Content.ReadAsStringAsync());

        var editPath = detailsPath.Replace("Details", "Edit", StringComparison.Ordinal);
        var editToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, editPath);
        using var editResponse = await client.PostAsync(editPath, EndToEndHttpTestHelpers.CreateForm(
            editToken,
            ("Name", "Proyecto E2E actualizado"),
            ("Description", "Descripción modificada"),
            ("StartDate", startDate),
            ("Status", "0")));

        Assert.Equal(HttpStatusCode.Redirect, editResponse.StatusCode);
        using var updatedDetailsResponse = await client.GetAsync(detailsPath);
        Assert.Contains("Proyecto E2E actualizado", await updatedDetailsResponse.Content.ReadAsStringAsync());

        var deletePath = detailsPath.Replace("Details", "Delete", StringComparison.Ordinal);
        var deleteToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, deletePath);
        using var deleteResponse = await client.PostAsync(deletePath, EndToEndHttpTestHelpers.CreateForm(deleteToken));

        Assert.Equal(HttpStatusCode.Redirect, deleteResponse.StatusCode);
        using var afterDeleteResponse = await client.GetAsync(detailsPath);
        Assert.Equal(HttpStatusCode.NotFound, afterDeleteResponse.StatusCode);
    }

    [Fact]
    public async Task User_CannotViewOrModifyAnotherOwnersProject()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var ownerClient = factory.CreateClient(new() { AllowAutoRedirect = false });
        using var otherClient = factory.CreateClient(new() { AllowAutoRedirect = false });
        await RegisterAndSignInAsync(ownerClient, "first-owner@example.com");
        await RegisterAndSignInAsync(otherClient, "second-owner@example.com");

        var startDate = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var createToken = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(ownerClient, "/Projects/Create");
        using var createResponse = await ownerClient.PostAsync("/Projects/Create", EndToEndHttpTestHelpers.CreateForm(
            createToken,
            ("Name", "Proyecto privado"),
            ("Description", "Solo para su propietario"),
            ("StartDate", startDate),
            ("Status", "0")));

        Assert.Equal(HttpStatusCode.Redirect, createResponse.StatusCode);
        var detailsPath = createResponse.Headers.Location?.OriginalString;
        Assert.NotNull(detailsPath);

        using var detailsResponse = await otherClient.GetAsync(detailsPath);
        using var editResponse = await otherClient.GetAsync(detailsPath.Replace("Details", "Edit", StringComparison.Ordinal));
        using var deleteResponse = await otherClient.GetAsync(detailsPath.Replace("Details", "Delete", StringComparison.Ordinal));
        using var listResponse = await otherClient.GetAsync("/Projects");
        using var ownerListResponse = await ownerClient.GetAsync("/Projects");

        Assert.Equal(HttpStatusCode.NotFound, detailsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, editResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);
        // La lista debe cargar: una página de error tampoco contendría el nombre del proyecto.
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        Assert.DoesNotContain("Proyecto privado", await listResponse.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, ownerListResponse.StatusCode);
        Assert.Contains("Proyecto privado", await ownerListResponse.Content.ReadAsStringAsync());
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
}
