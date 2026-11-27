using System.Net;
using System.Text.RegularExpressions;
using Xunit;

namespace ProjectHub.Tests.EndToEnd;

internal static class EndToEndHttpTestHelpers
{
    public static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"", RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"No se encontró el token antiforgery en {path}.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    public static FormUrlEncodedContent CreateForm(string token, params (string Key, string Value)[] values)
    {
        var form = values.Select(value => new KeyValuePair<string, string>(value.Key, value.Value)).ToList();
        form.Add(new KeyValuePair<string, string>("__RequestVerificationToken", token));
        return new FormUrlEncodedContent(form);
    }
}
