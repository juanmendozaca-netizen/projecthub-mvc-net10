using System.Net;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace ProjectHub.Tests.EndToEnd;

public class HardeningEndToEndTests
{
    [Fact]
    public async Task Responses_IncludeSecurityHeaders()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");

        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
    }

    [Fact]
    public async Task UnknownPage_ShowsSpanishPageAndKeeps404()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/no-existe");
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Página no encontrada", html);
    }

    [Fact]
    public async Task Login_RejectsRequestsAboveTheLimit()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var limited = factory.WithWebHostBuilder(
            builder => builder.UseSetting("RateLimiting:AuthenticationPerMinute", "2"));
        using var client = limited.CreateClient(new() { AllowAutoRedirect = false });
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Login");

        var statuses = new List<HttpStatusCode>();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            using var response = await client.PostAsync("/Account/Login", EndToEndHttpTestHelpers.CreateForm(
                token, ("Email", "nadie@example.com"), ("Password", "Incorrecta123!")));
            statuses.Add(response.StatusCode);
            if (attempt == 2)
            {
                var html = await response.Content.ReadAsStringAsync();
                Assert.Contains("Demasiados intentos", html);
            }
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
        using var page = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Fact]
    public async Task Register_ShowsPasswordPolicyAndSpanishIdentityErrors()
    {
        using var factory = new ProjectHubWebApplicationFactory();
        using var client = factory.CreateClient(new() { AllowAutoRedirect = false });
        var form = WebUtility.HtmlDecode(await client.GetStringAsync("/Account/Register"));
        var token = await EndToEndHttpTestHelpers.GetAntiforgeryTokenAsync(client, "/Account/Register");

        using var response = await client.PostAsync("/Account/Register", EndToEndHttpTestHelpers.CreateForm(
            token, ("Email", "debil@example.com"), ("Password", "abcdefg"), ("ConfirmPassword", "abcdefg")));
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());

        Assert.Contains("al menos una mayúscula", form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("La contraseña debe incluir al menos un número.", html);
        Assert.Contains("La contraseña debe incluir al menos una letra mayúscula.", html);
    }
}
