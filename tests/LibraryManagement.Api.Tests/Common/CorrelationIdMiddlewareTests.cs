
using LibraryManagement.Api.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;

namespace LibraryManagement.Api.Tests.Common;

public class CorrelationIdMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_WithCorrelationId_ReturnsSameId()
    {
        // Arrange
        var correlationId = Guid.NewGuid().ToString();

        var context = new DefaultHttpContext();
        context.Request.Headers["X-Correlation-Id"] = correlationId;

        var logger = Mock.Of<ILogger<CorrelationIdMiddleware>>();

        var middleware = new CorrelationIdMiddleware(
            _ => Task.CompletedTask,
            logger);

        // Act
        await middleware.InvokeAsync(context);

        await context.Response.StartAsync();

        // Assert
        Assert.Equal(
            correlationId,
            context.Response.Headers["X-Correlation-Id"].ToString());

        Assert.Equal(
            correlationId,
            context.Items["X-Correlation-Id"]);
    }

    [Fact]
    public async Task InvokeAsync_WithoutCorrelationId_GeneratesNewId()
    {
        // Arrange
        var context = new DefaultHttpContext();

        var logger = Mock.Of<ILogger<CorrelationIdMiddleware>>();

        var middleware = new CorrelationIdMiddleware(
            _ => Task.CompletedTask,
            logger);

        // Act
        await middleware.InvokeAsync(context);

        await context.Response.StartAsync();

        // Assert
        var correlationId = context.Response.Headers["X-Correlation-Id"]
            .ToString();

        Assert.True(Guid.TryParse(correlationId, out _));

        Assert.Equal(
            correlationId,
            context.Items["X-Correlation-Id"]);
    }
}
