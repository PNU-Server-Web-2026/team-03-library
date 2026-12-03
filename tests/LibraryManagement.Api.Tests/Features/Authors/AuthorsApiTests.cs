using System.Net;
using System.Net.Http.Json;
using LibraryManagement.Api.Features.Authors;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace LibraryManagement.Api.Tests.Features.Authors;

public class AuthorsApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetAll_ReturnsOkAndArray()
    {
        var response = await _client.GetAsync("/api/authors");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var authors = await response.Content.ReadFromJsonAsync<List<AuthorResponse>>();
        Assert.NotNull(authors);
    }

    [Fact]
    public async Task GetById_WhenAuthorNotFound_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/authors/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_CreatesAuthor_ReturnsCreatedWithLocationHeaderAndBody()
    {
        var request = new CreateAuthorRequest("Taras", "Shevchenko", 1814, "Ukraine");

        var response = await _client.PostAsJsonAsync("/api/authors", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var created = await response.Content.ReadFromJsonAsync<AuthorResponse>();
        Assert.NotNull(created);
        Assert.True(created.Id > 0);
        Assert.Equal("Taras", created.FirstName);
        Assert.Equal("Shevchenko", created.LastName);

        var getResponse = await _client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Put_WhenAuthorExists_UpdatesAndReturnsNoContent()
    {
        var postResponse = await _client.PostAsJsonAsync("/api/authors",
            new CreateAuthorRequest("Ivan", "Franko", 1856, "Ukraine"));
        var created = await postResponse.Content.ReadFromJsonAsync<AuthorResponse>();
        Assert.NotNull(created);

        var updateRequest = new UpdateAuthorRequest("Ivan", "Franko", 1856, "Austro-Hungarian Empire");
        var putResponse = await _client.PutAsJsonAsync($"/api/authors/{created.Id}", updateRequest);

        Assert.Equal(HttpStatusCode.NoContent, putResponse.StatusCode);

        var updatedAuthor = await _client.GetFromJsonAsync<AuthorResponse>($"/api/authors/{created.Id}");
        Assert.NotNull(updatedAuthor);
        Assert.Equal("Austro-Hungarian Empire", updatedAuthor.Country);
    }

    [Fact]
    public async Task Put_WhenAuthorNotFound_ReturnsNotFound()
    {
        var updateRequest = new UpdateAuthorRequest("Unknown", "User", null, null);

        var response = await _client.PutAsJsonAsync("/api/authors/99999", updateRequest);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_WhenAuthorExists_ReturnsNoContentAndDeletes()
    {
        var postResponse = await _client.PostAsJsonAsync("/api/authors",
            new CreateAuthorRequest("Lesya", "Ukrainka", 1871, "Ukraine"));
        var created = await postResponse.Content.ReadFromJsonAsync<AuthorResponse>();
        Assert.NotNull(created);

        var deleteResponse = await _client.DeleteAsync($"/api/authors/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await _client.GetAsync($"/api/authors/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_WhenAuthorNotFound_ReturnsNotFound()
    {
        var response = await _client.DeleteAsync("/api/authors/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task PutAndDelete_ConcurrentRequests_DoesNotReturnInternalServerError()
    {
        var postResponse = await _client.PostAsJsonAsync("/api/authors",
            new CreateAuthorRequest("Concurrent", "Author", 2000, "Ukraine"));
        var created = await postResponse.Content.ReadFromJsonAsync<AuthorResponse>();
        Assert.NotNull(created);

        var updateRequest = new UpdateAuthorRequest("Concurrent", "Updated", 2000, "Ukraine");

        var putTask = _client.PutAsJsonAsync($"/api/authors/{created.Id}", updateRequest);
        var deleteTask = _client.DeleteAsync($"/api/authors/{created.Id}");

        var responses = await Task.WhenAll(putTask, deleteTask);

        foreach (var response in responses)
        {
            Assert.NotEqual(HttpStatusCode.InternalServerError, response.StatusCode);

            Assert.True(
                response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound,
                $"Unexpected status code: {response.StatusCode}"
            );
        }
    }

    [Fact]
    public async Task PutAndGet_ConcurrentRequests_NeverReturnMixedState()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/api/authors",
            new CreateAuthorRequest("InitialFirst", "InitialLast", 1900, "InitialCountry"));
        var created = await createResponse.Content.ReadFromJsonAsync<AuthorResponse>();
        Assert.NotNull(created);

        var stateA = new UpdateAuthorRequest("FirstA", "LastA", 1111, "CountryA");
        var stateB = new UpdateAuthorRequest("FirstB", "LastB", 2222, "CountryB");

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        var putTaskA = Task.Run(async () =>
        {
            while (!cts.IsCancellationRequested)
            {
                var response = await _client.PutAsJsonAsync($"/api/authors/{created.Id}", stateA, cts.Token);
                Assert.NotEqual(HttpStatusCode.InternalServerError, response.StatusCode);
            }
        }, cts.Token);

        var putTaskB = Task.Run(async () =>
        {
            while (!cts.IsCancellationRequested)
            {
                var response = await _client.PutAsJsonAsync($"/api/authors/{created.Id}", stateB, cts.Token);
                Assert.NotEqual(HttpStatusCode.InternalServerError, response.StatusCode);
            }
        }, cts.Token);

        var readResponses = new List<AuthorResponse>();
        var lockObj = new Lock();

        var getTask = Task.Run(async () =>
        {
            while (!cts.IsCancellationRequested)
            {
                var response = await _client.GetAsync($"/api/authors/{created.Id}", cts.Token);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);

                var dto = await response.Content.ReadFromJsonAsync<AuthorResponse>(cancellationToken: cts.Token);
                if (dto is not null)
                {
                    lock (lockObj)
                    {
                        readResponses.Add(dto);
                    }
                }
            }
        }, cts.Token);

        try
        {
            await Task.WhenAll(putTaskA, putTaskB, getTask);
        }
        catch (OperationCanceledException)
        {
            // Очікуване завершення циклу після таймауту
        }

        Assert.NotEmpty(readResponses);

        foreach (var dto in readResponses)
        {
            var matchesA =
                dto.FirstName == stateA.FirstName &&
                dto.LastName == stateA.LastName &&
                dto.BirthYear == stateA.BirthYear &&
                dto.Country == stateA.Country;

            var matchesB =
                dto.FirstName == stateB.FirstName &&
                dto.LastName == stateB.LastName &&
                dto.BirthYear == stateB.BirthYear &&
                dto.Country == stateB.Country;

            Assert.True(
                matchesA || matchesB,
                $"Mixed state detected: FirstName={dto.FirstName}, LastName={dto.LastName}, BirthYear={dto.BirthYear}, Country={dto.Country}");
        }
    }
}