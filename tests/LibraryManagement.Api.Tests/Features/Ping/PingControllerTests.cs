using System.Reflection;
using LibraryManagement.Api.Features.Ping;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Time.Testing;

namespace LibraryManagement.Api.Tests.Features.Ping;

/// <summary>
/// Unit-тести контролера Ping: час береться з інжектованого TimeProvider,
/// тому в тестах підміняємо його на FakeTimeProvider.
/// </summary>
public class PingControllerTests
{
    [Fact]
    public void Get_ReturnsPongWithTimeFromTimeProvider()
    {
        var start = new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
        var fakeTime = new FakeTimeProvider(start);
        var controller = new PingController(fakeTime);

        var utc = GetUtc(controller.Get());

        Assert.Equal(start.UtcDateTime, utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    [Fact]
    public void Get_ReflectsAdvancedTime()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var controller = new PingController(fakeTime);

        fakeTime.Advance(TimeSpan.FromHours(2));

        var utc = GetUtc(controller.Get());

        Assert.Equal(fakeTime.GetUtcNow().UtcDateTime, utc);
        Assert.Equal(DateTimeKind.Utc, utc.Kind);
    }

    private static DateTime GetUtc(IActionResult result)
    {
        var ok = Assert.IsType<OkObjectResult>(result);
        var utcProperty = ok.Value!.GetType().GetProperty("utc", BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(utcProperty);
        return Assert.IsType<DateTime>(utcProperty.GetValue(ok.Value));
    }
}
