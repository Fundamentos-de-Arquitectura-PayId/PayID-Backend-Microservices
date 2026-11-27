using MediatR;
using PayId.Security.Domain.Model;
using PayId.Security.Domain.Repositories;
using PayId.Shared.Domain;

namespace PayId.Security.Application.Devices;

/// <summary>Registra (o actualiza si ya existe) un dispositivo de confianza.</summary>
public sealed record RegisterDeviceCommand(Guid UserId, string DeviceId, string Name, DevicePlatform Platform, string? PushToken) : IRequest<RegisterDeviceResult>;

public sealed class RegisterDeviceCommandHandler(IDeviceRepository devices, IUnitOfWork unitOfWork, IClock clock) : IRequestHandler<RegisterDeviceCommand, RegisterDeviceResult>
{
    private readonly IDeviceRepository _devices = devices;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<RegisterDeviceResult> Handle(RegisterDeviceCommand request, CancellationToken ct)
    {
        var existing = await _devices.FindByDeviceIdAsync(request.UserId, request.DeviceId, ct);
        if (existing is not null)
        {
            existing.Refresh(request.Name, request.PushToken, _clock.UtcNow);
            await _unitOfWork.SaveChangesAsync(ct);
            return new RegisterDeviceResult(DeviceDto.From(existing), false);
        }
        var active = await _devices.ListActiveAsync(request.UserId, ct);
        var device = TrustedDevice.Register(request.UserId, request.DeviceId, request.Name, request.Platform, request.PushToken, active.Count, _clock.UtcNow);
        _devices.Add(device);
        await _unitOfWork.SaveChangesAsync(ct);
        return new RegisterDeviceResult(DeviceDto.From(device), true);
    }
}

public sealed record RevokeDeviceCommand(Guid Id, Guid RequesterId) : IRequest;

public sealed class RevokeDeviceCommandHandler(IDeviceRepository devices, IUnitOfWork unitOfWork) : IRequestHandler<RevokeDeviceCommand>
{
    private readonly IDeviceRepository _devices = devices;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task Handle(RevokeDeviceCommand request, CancellationToken ct)
    {
        var device = await _devices.FindAsync(request.Id, ct) ?? throw new NotFoundException("El dispositivo no existe.");
        device.EnsureOwnedBy(request.RequesterId);
        device.Revoke();
        await _unitOfWork.SaveChangesAsync(ct);
    }
}

public sealed record ListDevicesQuery(Guid UserId) : IRequest<IReadOnlyList<DeviceDto>>;

public sealed class ListDevicesQueryHandler(IDeviceRepository devices) : IRequestHandler<ListDevicesQuery, IReadOnlyList<DeviceDto>>
{
    private readonly IDeviceRepository _devices = devices;

    public async Task<IReadOnlyList<DeviceDto>> Handle(ListDevicesQuery request, CancellationToken ct) =>
        (await _devices.ListActiveAsync(request.UserId, ct)).Select(DeviceDto.From).ToList();
}
