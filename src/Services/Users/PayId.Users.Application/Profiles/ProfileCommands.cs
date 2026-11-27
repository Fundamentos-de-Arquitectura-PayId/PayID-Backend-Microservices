using MediatR;
using PayId.Users.Domain.Model;
using PayId.Users.Domain.Repositories;
using PayId.Shared.Domain;

namespace PayId.Users.Application.Profiles;

/// <summary>Crea el perfil al consumir UserRegistered (idempotente).</summary>
public sealed record CreateUserProfileCommand(Guid UserId, string FullName, string? Email, string? Phone) : IRequest;

public sealed class CreateUserProfileCommandHandler(IUserProfileRepository profiles, IUnitOfWork unitOfWork, IClock clock) : IRequestHandler<CreateUserProfileCommand>
{
    private readonly IUserProfileRepository _profiles = profiles;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task Handle(CreateUserProfileCommand request, CancellationToken ct)
    {
        if (await _profiles.FindAsync(request.UserId, ct) is not null) return;
        _profiles.Add(UserProfile.Create(request.UserId, request.FullName, request.Email, request.Phone, _clock.UtcNow));
        await _unitOfWork.SaveChangesAsync(ct);
    }
}

/// <summary>Actualiza los datos personales del propio usuario.</summary>
public sealed record UpdateUserProfileCommand(Guid UserId, Guid RequesterId, string FullName, string? Phone, string? Address, DateOnly? BirthDate) : IRequest<UserProfileDto>;

public sealed class UpdateUserProfileCommandHandler(IUserProfileRepository profiles, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<UpdateUserProfileCommand, UserProfileDto>
{
    private readonly IUserProfileRepository _profiles = profiles;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<UserProfileDto> Handle(UpdateUserProfileCommand request, CancellationToken ct)
    {
        if (request.UserId != request.RequesterId) throw new ForbiddenException("Solo puede modificar su propio perfil.");
        var profile = await _profiles.FindAsync(request.UserId, ct);
        if (profile is null)
        {
            // El evento UserRegistered aún no llegó (consistencia eventual): se crea el perfil.
            profile = UserProfile.Create(request.UserId, request.FullName, null, request.Phone, _clock.UtcNow);
            _profiles.Add(profile);
        }
        profile.Update(request.FullName, request.Phone, request.Address, request.BirthDate, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(ct);
        return UserProfileDto.From(profile);
    }
}

public sealed record GetUserProfileQuery(Guid UserId, Guid RequesterId) : IRequest<UserProfileDto>;

public sealed class GetUserProfileQueryHandler(IUserProfileRepository profiles) : IRequestHandler<GetUserProfileQuery, UserProfileDto>
{
    private readonly IUserProfileRepository _profiles = profiles;

    public async Task<UserProfileDto> Handle(GetUserProfileQuery request, CancellationToken ct)
    {
        if (request.UserId != request.RequesterId) throw new ForbiddenException("Solo puede consultar su propio perfil.");
        var profile = await _profiles.FindAsync(request.UserId, ct) ?? throw new NotFoundException("El perfil aún no existe.");
        return UserProfileDto.From(profile);
    }
}

/// <summary>Define o cambia el PIN transaccional (BCrypt). Para cambiarlo se exige el PIN actual.</summary>
public sealed record ChangePinCommand(Guid UserId, Guid RequesterId, string? CurrentPin, string NewPin) : IRequest;

public sealed class ChangePinCommandHandler(IUserProfileRepository profiles, IPinHasher hasher, IUnitOfWork unitOfWork, IClock clock) : IRequestHandler<ChangePinCommand>
{
    private readonly IUserProfileRepository _profiles = profiles;
    private readonly IPinHasher _hasher = hasher;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task Handle(ChangePinCommand request, CancellationToken ct)
    {
        if (request.UserId != request.RequesterId) throw new ForbiddenException("Solo puede cambiar su propio PIN.");
        var profile = await _profiles.FindAsync(request.UserId, ct) ?? throw new NotFoundException("El perfil aún no existe.");
        if (profile.HasPin && (request.CurrentPin is null || !_hasher.Verify(request.CurrentPin, profile.PinHash!)))
            throw new UnauthorizedException("El PIN actual no es correcto.");
        UserProfile.EnsureValidPin(request.NewPin);
        profile.SetPinHash(_hasher.Hash(request.NewPin), _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}
