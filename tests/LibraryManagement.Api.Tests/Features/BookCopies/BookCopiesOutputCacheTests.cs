using System.Net;
using System.Net.Http.Json;
using LibraryManagement.Api.Features.BookCopies;

namespace LibraryManagement.Api.Tests.Features.BookCopies;

[Collection(ApiCollection.Name)]
public class BookCopiesOutputCacheTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    private const string Url = "/api/book-copies";

    [Fact]
    public async Task GetAll_IsInvalidatedAfterCreate()
    {
        var first = await CreateAsync("INV-100001");

        var firstListResponse = await Client.GetAsync(Url);
        Assert.Equal(HttpStatusCode.OK, firstListResponse.StatusCode);
        var firstList = await firstListResponse.Content.ReadFromJsonAsync<List<BookCopyResponse>>();
        Assert.NotNull(firstList);
        Assert.Contains(first, firstList);

        var second = await CreateAsync("INV-100002");

        var secondListResponse = await Client.GetAsync(Url);
        Assert.Equal(HttpStatusCode.OK, secondListResponse.StatusCode);
        var secondList = await secondListResponse.Content.ReadFromJsonAsync<List<BookCopyResponse>>();
        Assert.NotNull(secondList);
        Assert.Contains(first, secondList);
        Assert.Contains(second, secondList);
    }

    private async Task<BookCopyResponse> CreateAsync(string inventoryNumber)
    {
        var response = await Client.PostAsJsonAsync(
            Url,
            new CreateBookCopyRequest(inventoryNumber, BookCopyCondition.Good, "A-1"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BookCopyResponse>())!;
    }
}
