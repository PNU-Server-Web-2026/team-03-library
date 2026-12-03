using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace LibraryManagement.Api.Tests.Features.Health;

[Collection(ApiCollection.Name)]
public class HealthTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task GetHealth_ReturnsOkWithHealthyJsonStatus()
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);

        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());
        Assert.Empty(document.RootElement.GetProperty("checks").EnumerateArray());
    }

    [Fact]
    public async Task GetHealthReady_WhenDatabaseIsAvailable_ReturnsOkWithDatabaseCheck()
    {
        using var client = Factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);

        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());

        var checks = document.RootElement.GetProperty("checks").EnumerateArray().ToList();
        var dbCheck = Assert.Single(checks);
        Assert.Equal("database", dbCheck.GetProperty("name").GetString());
        Assert.Equal("Healthy", dbCheck.GetProperty("status").GetString());
    }

    [Fact]
    public async Task GetHealthReady_WhenDatabaseIsUnavailable_ReturnsServiceUnavailable()
    {
        await using var brokenDbFactory = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting(
                "ConnectionStrings:Default",
                "Host=127.0.0.1;Port=59999;Database=unavailable;Username=postgres;Password=postgres;Timeout=1");
        });

        using var client = brokenDbFactory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var document = await JsonDocument.ParseAsync(stream);

        Assert.Equal("Unhealthy", document.RootElement.GetProperty("status").GetString());

        var dbCheck = Assert.Single(document.RootElement.GetProperty("checks").EnumerateArray());
        Assert.Equal("database", dbCheck.GetProperty("name").GetString());
        Assert.Equal("Unhealthy", dbCheck.GetProperty("status").GetString());
    }
}