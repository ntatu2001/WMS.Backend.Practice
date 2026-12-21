using System.Net;
using WMS.Practice.APIs;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WMS.Practice.Infrastructure.Identity;
using WMS.Practice.Infrastructure.Services.Auth;

namespace WMS.Practice.Tests;

/// <summary>A test that is skipped (not failed) when no PostgreSQL server is reachable.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (!TestEnvironment.IsAvailable)
        {
            Skip = TestEnvironment.UnavailableReason;
        }
    }
}

/// <summary>Theory version of <see cref="PostgresFactAttribute"/>.</summary>
public sealed class PostgresTheoryAttribute : TheoryAttribute
{
    public PostgresTheoryAttribute()
    {
        if (!TestEnvironment.IsAvailable)
        {
            Skip = TestEnvironment.UnavailableReason;
        }
    }
}

/// <summary>Starts the real API on the seeded test database.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>
{
    public ApiFixture()
    {
        // Sets ConnectionStrings__DefaultConnection, so it must run before the host is built.
        TestEnvironment.EnsureReady();
    }

    public string TokenFor(string role)
    {
        using var scope = Services.CreateScope();
        var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();
        var user = new AppUser { Id = "test-" + role, UserName = "test-" + role };
        return tokens.GenerateAccessToken(user, new List<string> { role }).AccessToken;
    }

    public async Task<ApiResult> GetAsync(string url, string? role = "Manager")
    {
        var client = CreateClient();
        if (role is not null)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));
        }

        var response = await client.GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();
        JsonDocument? json = null;
        if (body.Length > 0 && body.TrimStart().StartsWith('{'))
        {
            json = JsonDocument.Parse(body);
        }
        return new ApiResult(response.StatusCode, body, json?.RootElement ?? default);
    }
}

public sealed record ApiResult(HttpStatusCode Status, string Body, JsonElement Json)
{
    public JsonElement Rows => Json.GetProperty("rows");

    public IEnumerable<JsonElement> RowList => Rows.EnumerateArray();

    /// <summary>The value of one string property over all rows, in order.</summary>
    public string[] Column(string property) => RowList.Select(r => r.GetProperty(property).GetString()!).ToArray();

    public JsonElement Row(string property, string value) =>
        RowList.Single(r => r.GetProperty(property).GetString() == value);

    public JsonElement RowWhere(params (string Property, string Value)[] keys) =>
        RowList.Single(r => keys.All(k => r.GetProperty(k.Property).GetString() == k.Value));
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture> { }
