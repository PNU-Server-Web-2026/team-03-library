namespace LibraryManagement.Api.Features.Auth;

public sealed record RegisterRequest(string Email, string Password);

public sealed record RegisterResponse(int Id, string Email);
