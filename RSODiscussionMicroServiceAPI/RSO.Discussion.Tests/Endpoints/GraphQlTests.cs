using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace RSO.Discussion.Tests.Endpoints;

public sealed class GraphQlTests
{
    private sealed class Factory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            // Deliberately unreachable loopback only; neither query uses the DB.
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DiscussionServicesRSOdB"] =
                        "Host=127.0.0.1;Port=1;Database=placeholder;Username=placeholder;Password=placeholder"
                }));
        }
    }

    [Fact]
    public async Task OriginalHelloRouteIsReachable()
    {
        using var factory = new Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/graphql", new { query = "{ hello }" }, TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        Assert.Equal("Hello World!", json.RootElement.GetProperty("data").GetProperty("hello").GetString());
    }

    [Fact]
    public async Task UnknownFieldReturnsGraphQlErrorWithoutExposingConnectionDetails()
    {
        using var factory = new Factory();
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var response = await client.PostAsJsonAsync("/graphql", new { query = "{ unknownField }" }, TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        Assert.True(json.RootElement.GetProperty("errors").GetArrayLength() > 0);
        Assert.DoesNotContain("Password=", body, StringComparison.OrdinalIgnoreCase);
    }
}
