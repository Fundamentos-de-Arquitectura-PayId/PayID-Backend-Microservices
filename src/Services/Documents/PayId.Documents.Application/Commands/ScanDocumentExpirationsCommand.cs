using MediatR;
using PayId.Documents.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Documents.Application.Commands;

/// <summary>US9: detecta documentos por vencer (30 días) y vencidos, y publica los eventos de alerta.</summary>
public sealed record ScanDocumentExpirationsCommand : IRequest<ExpirationScanResult>;

public sealed record ExpirationScanResult(int Expiring, int Expired);

public sealed class ScanDocumentExpirationsCommandHandler(IDocumentRepository documents, IEventPublisher events, IUnitOfWork unitOfWork, IClock clock)
    : IRequestHandler<ScanDocumentExpirationsCommand, ExpirationScanResult>
{
    private readonly IDocumentRepository _documents = documents;
    private readonly IEventPublisher _events = events;
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IClock _clock = clock;

    public async Task<ExpirationScanResult> Handle(ScanDocumentExpirationsCommand request, CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var today = DateOnly.FromDateTime(now);
        int expiring = 0, expired = 0;
        foreach (var document in await _documents.ListWithExpiryBeforeAsync(today.AddDays(Domain.Model.Document.ExpiryAlertDays), ct))
        {
            if (document.HasExpired(today))
            {
                document.Expire();
                await _events.PublishAsync(new DocumentExpired(document.Id, document.OwnerUserId, document.Type.ToString(), document.ExpiryDate!.Value), ct);
                expired++;
            }
            else if (document.NeedsExpiryAlert(today))
            {
                document.MarkExpiryAlertSent(now);
                await _events.PublishAsync(new DocumentExpiring(document.Id, document.OwnerUserId, document.Type.ToString(),
                    document.ExpiryDate!.Value, document.DaysToExpiry(today)!.Value), ct);
                expiring++;
            }
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return new ExpirationScanResult(expiring, expired);
    }
}
