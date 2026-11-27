using MediatR;
using PayId.Documents.Domain.Model;
using PayId.Documents.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Documents.Application.Commands;

/// <summary>US17 / US3: registra un documento; si es DNI se inicia la validación con RENIEC vía evento.</summary>
public sealed record RegisterDocumentCommand(Guid OwnerUserId, Guid? ProfileId, DocumentType Type, string Number, DateOnly? IssueDate, DateOnly? ExpiryDate)
    : IRequest<DocumentDto>;

public sealed class RegisterDocumentCommandHandler(IDocumentRepository documents, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<RegisterDocumentCommand, DocumentDto>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<DocumentDto> Handle(RegisterDocumentCommand request, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var document = Document.Register(request.OwnerUserId, request.ProfileId, request.Type, request.Number, request.IssueDate, request.ExpiryDate, now);
        if (await _documents.ExistsAsync(document.OwnerUserId, document.Type, document.Number, ct))
            throw new ConflictException("El documento ya está registrado.");
        _documents.Add(document);
        await _events.PublishAsync(new DocumentRegistered(document.Id, document.OwnerUserId, document.ProfileId, document.Type.ToString(), document.Number, document.ExpiryDate), ct);
        await _unitOfWork.SaveChangesAsync(ct);
        return DocumentDto.From(document, DateOnly.FromDateTime(now));
    }
}

/// <summary>Elimina (lógicamente) un documento propio.</summary>
public sealed record DeleteDocumentCommand(Guid DocumentId, Guid RequesterId) : IRequest;

public sealed class DeleteDocumentCommandHandler(IDocumentRepository documents, IUnitOfWork unitOfWork) : IRequestHandler<DeleteDocumentCommand>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task Handle(DeleteDocumentCommand request, CancellationToken ct)
    {
        var document = await _documents.FindAsync(request.DocumentId, ct) ?? throw new NotFoundException("El documento no existe.");
        document.EnsureOwnedBy(request.RequesterId);
        document.Delete();
        await _unitOfWork.SaveChangesAsync(ct);
    }
}

/// <summary>US3: aplica el resultado de la validación de identidad publicado por Identidad.</summary>
public sealed record ApplyIdentityValidationResultCommand(Guid DocumentId, bool Verified, string? Reason) : IRequest;

public sealed class ApplyIdentityValidationResultCommandHandler(IDocumentRepository documents, IUnitOfWork unitOfWork)
    : IRequestHandler<ApplyIdentityValidationResultCommand>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task Handle(ApplyIdentityValidationResultCommand request, CancellationToken ct)
    {
        var document = await _documents.FindAsync(request.DocumentId, ct);
        if (document is null) return;
        if (request.Verified) document.MarkValidated();
        else document.MarkRejected(request.Reason ?? "Rechazado por RENIEC.");
        await _unitOfWork.SaveChangesAsync(ct);
    }
}
