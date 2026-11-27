using PayId.Security.Domain.Model;

namespace PayId.Security.Application;

public sealed record DeviceDto(Guid Id, string DeviceId, string Name, string Platform, DateTime RegisteredAtUtc, DateTime LastSeenAtUtc)
{
    public static DeviceDto From(TrustedDevice d) => new(d.Id, d.DeviceId, d.Name, d.Platform.ToString(), d.RegisteredAtUtc, d.LastSeenAtUtc);
}

public sealed record RegisterDeviceResult(DeviceDto Device, bool Created);

public sealed record IncidentDto(Guid Id, string Type, string Detail, DateTime OccurredAtUtc)
{
    public static IncidentDto From(SecurityIncident i) => new(i.Id, i.Type, i.Detail, i.OccurredAtUtc);
}
