using MediatR;
using PayId.Users.Domain.Model;
using PayId.Users.Domain.Repositories;
using PayId.Shared.Domain;

namespace PayId.Users.Application.Family;

/// <summary>US2: agrega un perfil familiar.</summary>
public sealed record CreateFamilyProfileCommand(Guid OwnerUserId, string FullName, Relationship Relationship, DateOnly BirthDate, string? Dni) : IRequest<FamilyProfileDto>;

public sealed class CreateFamilyProfileCommandHandler(IFamilyProfileRepository profiles, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<CreateFamilyProfileCommand, FamilyProfileDto>
{
    private readonly IFamilyProfileRepository _profiles = profiles;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<FamilyProfileDto> Handle(CreateFamilyProfileCommand request, CancellationToken ct)
    {
        var count = await _profiles.CountByOwnerAsync(request.OwnerUserId, ct);
        var profile = FamilyProfile.Create(request.OwnerUserId, request.FullName, request.Relationship, request.BirthDate, request.Dni, count, _clock.UtcNow);
        _profiles.Add(profile);
        await _unitOfWork.SaveChangesAsync(ct);
        return FamilyProfileDto.From(profile);
    }
}

/// <summary>US2: actualiza un perfil familiar propio.</summary>
public sealed record UpdateFamilyProfileCommand(Guid ProfileId, Guid RequesterId, string FullName, Relationship Relationship, DateOnly BirthDate, string? Dni) : IRequest<FamilyProfileDto>;

public sealed class UpdateFamilyProfileCommandHandler(IFamilyProfileRepository profiles, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<UpdateFamilyProfileCommand, FamilyProfileDto>
{
    private readonly IFamilyProfileRepository _profiles = profiles;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<FamilyProfileDto> Handle(UpdateFamilyProfileCommand request, CancellationToken ct)
    {
        var profile = await _profiles.FindAsync(request.ProfileId, ct) ?? throw new NotFoundException("El perfil familiar no existe.");
        profile.EnsureOwnedBy(request.RequesterId);
        profile.Update(request.FullName, request.Relationship, request.BirthDate, request.Dni, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(ct);
        return FamilyProfileDto.From(profile);
    }
}

/// <summary>US2: elimina un perfil familiar propio.</summary>
public sealed record DeleteFamilyProfileCommand(Guid ProfileId, Guid RequesterId) : IRequest;

public sealed class DeleteFamilyProfileCommandHandler(IFamilyProfileRepository profiles, IUnitOfWork unitOfWork) : IRequestHandler<DeleteFamilyProfileCommand>
{
    private readonly IFamilyProfileRepository _profiles = profiles;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task Handle(DeleteFamilyProfileCommand request, CancellationToken ct)
    {
        var profile = await _profiles.FindAsync(request.ProfileId, ct) ?? throw new NotFoundException("El perfil familiar no existe.");
        profile.EnsureOwnedBy(request.RequesterId);
        _profiles.Remove(profile);
        await _unitOfWork.SaveChangesAsync(ct);
    }
}

public sealed record ListFamilyProfilesQuery(Guid OwnerUserId) : IRequest<IReadOnlyList<FamilyProfileDto>>;

public sealed class ListFamilyProfilesQueryHandler(IFamilyProfileRepository profiles) : IRequestHandler<ListFamilyProfilesQuery, IReadOnlyList<FamilyProfileDto>>
{
    private readonly IFamilyProfileRepository _profiles = profiles;

    public async Task<IReadOnlyList<FamilyProfileDto>> Handle(ListFamilyProfilesQuery request, CancellationToken ct) =>
        (await _profiles.ListByOwnerAsync(request.OwnerUserId, ct)).Select(FamilyProfileDto.From).ToList();
}

public sealed record GetFamilyProfileQuery(Guid ProfileId, Guid RequesterId) : IRequest<FamilyProfileDto>;

public sealed class GetFamilyProfileQueryHandler(IFamilyProfileRepository profiles) : IRequestHandler<GetFamilyProfileQuery, FamilyProfileDto>
{
    private readonly IFamilyProfileRepository _profiles = profiles;

    public async Task<FamilyProfileDto> Handle(GetFamilyProfileQuery request, CancellationToken ct)
    {
        var profile = await _profiles.FindAsync(request.ProfileId, ct) ?? throw new NotFoundException("El perfil familiar no existe.");
        profile.EnsureOwnedBy(request.RequesterId);
        return FamilyProfileDto.From(profile);
    }
}
