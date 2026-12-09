using LibraryManagement.Api.Common.Caching;
using LibraryManagement.Api.Data;
using LibraryManagement.Api.Features.BookCopies;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Сервіси. Реєстрація сервісів зробіть тут: для кожної фічі є свій extension-метод
// у відповідній папці (наприклад, builder.Services.AddHotelsFeature();), див. CONTRIBUTING.md.
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOutputCache(options =>
{
    options.AddPolicy(OutputCachePolicies.BookCopiesList, policy =>
        policy
            .Expire(TimeSpan.FromSeconds(60))
            .SetVaryByQuery(["inventoryNumber", "condition", "location"])
            .Tag(OutputCachePolicies.BookCopiesTag));
});
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "Library Management API";
        document.Info.Version = "v1";
        document.Info.Description =
            "API для керування бібліотекою та читачами.";

        return Task.CompletedTask;
    });
});

builder.Services.AddBookCopiesFeature();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

// HTTP-конвеєр.
if (app.Environment.IsDevelopment())
{
    // OpenAPI-специфікація: /openapi/v1.json
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseOutputCache();

app.MapControllers();

app.Run();

// Доступний для інтеграційних тестів (WebApplicationFactory<Program>).
public partial class Program;
