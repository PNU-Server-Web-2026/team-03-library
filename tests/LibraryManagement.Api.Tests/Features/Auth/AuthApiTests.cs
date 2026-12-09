using System.Net;
using System.Net.Http.Json;
using LibraryManagement.Api.Data;
using LibraryManagement.Api.Features.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LibraryManagement.Api.Tests.Features.Auth;

[Collection(ApiCollection.Name)]
public class AuthApiTests(ApiFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Register_ValidRequest_ReturnsCreatedAndStoresPasswordHash()
    {
        var request = new RegisterRequest("reader@example.com", "Password1");

        var response = await Client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<RegisterResponse>();
        Assert.NotNull(body);
        Assert.True(body.Id > 0);
        Assert.Equal("reader@example.com", body.Email);

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.SingleAsync(u => u.Email == "reader@example.com");

        Assert.NotEqual("Password1", user.PasswordHash);
        Assert.False(string.IsNullOrWhiteSpace(user.PasswordHash));

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var verify = hasher.VerifyHashedPassword(user, user.PasswordHash!, "Password1");
        Assert.NotEqual(PasswordVerificationResult.Failed, verify);
    }

    [Fact]
    public async Task Register_WeakPassword_ReturnsBadRequest()
    {
        var request = new RegisterRequest("weak@example.com", "short");

        var response = await Client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Contains(problem.Errors.Keys, k => k == nameof(RegisterRequest.Password));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var request = new RegisterRequest("dup@example.com", "Password1");

        var first = await Client.PostAsJsonAsync("/api/auth/register", request);
        var second = await Client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
