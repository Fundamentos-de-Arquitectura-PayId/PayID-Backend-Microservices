using MediatR;
using PayId.Security.Domain.Model;
using PayId.Security.Domain.Repositories;

namespace PayId.Security.Application.Incidents;

/// <summary>Registra un incidente a partir de un evento (idempotente por EventId).</summary>
public sealed record RecordIncidentCommand(Guid UserId, string Type, string Detail, DateTime OccurredAtUtc, Guid SourceEventId) : IRequest;

public sealed class RecordIncidentCommandHandler(IIncidentRepository incidents, IUnitOfWork unitOfWork) : IRequestHandler<RecordIncidentCommand>
{
    private readonly IIncidentRepository _incidents = incidents;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task Handle(RecordIncidentCommand request, CancellationToken ct)
    {
        if (await _incidents.ExistsForEventAsync(request.SourceEventId, ct)) return;
        _incidents.Add(SecurityIncident.Create(request.UserId, request.Type, request.Detail, request.OccurredAtUtc, request.SourceEventId));
        await _unitOfWork.SaveChangesAsync(ct);
    }
}

public sealed record ListIncidentsQuery(Guid UserId) : IRequest<IReadOnlyList<IncidentDto>>;

public sealed class ListIncidentsQueryHandler(IIncidentRepository incidents) : IRequestHandler<ListIncidentsQuery, IReadOnlyList<IncidentDto>>
{
    private readonly IIncidentRepository _incidents = incidents;

    public async Task<IReadOnlyList<IncidentDto>> Handle(ListIncidentsQuery request, CancellationToken ct) =>
        (await _incidents.ListByUserAsync(request.UserId, ct)).Select(IncidentDto.From).ToList();
}
