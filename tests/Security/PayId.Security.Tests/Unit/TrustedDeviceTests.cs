using PayId.Security.Domain.Model;
using PayId.Shared.Domain;

namespace PayId.Security.Tests.Unit;

public class TrustedDeviceTests
{
    [Fact]
    public void Sixth_active_device_is_rejected()
    {
        var act = () => TrustedDevice.Register(Guid.NewGuid(), "d6", "Tablet", DevicePlatform.Android, null, 5, DateTime.UtcNow);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("device_limit");
    }

    [Fact]
    public void Refresh_updates_last_seen_and_keeps_push_token_when_missing()
    {
        var device = TrustedDevice.Register(Guid.NewGuid(), "d1", "Pixel", DevicePlatform.Android, "token-1", 0, DateTime.UtcNow.AddDays(-1));
        var now = DateTime.UtcNow;
        device.Refresh("", null, now);
        device.LastSeenAtUtc.Should().Be(now);
        device.PushToken.Should().Be("token-1");
        device.Name.Should().Be("Pixel");
    }
}
