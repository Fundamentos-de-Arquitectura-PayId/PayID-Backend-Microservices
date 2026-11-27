using Moq;
using PayId.Documents.Application.Commands;
using PayId.Documents.Domain.Model;
using PayId.Documents.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Documents.Tests.Unit;

public class ScanDocumentExpirationsCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Publishes_DocumentExpiring_and_DocumentExpired()
    {
        var today = DateOnly.FromDateTime(Now);
        var expiring = Document.Register(Guid.NewGuid(), null, DocumentType.Passport, "P1", null, today.AddDays(7), Now.AddYears(-1));
        var expired = Document.Register(Guid.NewGuid(), null, DocumentType.DriverLicense, "L1", null, today.AddDays(-1), Now.AddYears(-1));
        var repo = new Mock<IDocumentRepository>();
        repo.Setup(r => r.ListWithExpiryBeforeAsync(It.IsAny<DateOnly>(), It.IsAny<CancellationToken>())).ReturnsAsync([expiring, expired]);
        var events = new Mock<IEventPublisher>();
        var clock = new Mock<IClock>();
        clock.Setup(c => c.UtcNow).Returns(Now);

        var handler = new ScanDocumentExpirationsCommandHandler(repo.Object, events.Object, Mock.Of<IUnitOfWork>(), clock.Object);
        var result = await handler.Handle(new ScanDocumentExpirationsCommand(), default);

        result.Should().Be(new ExpirationScanResult(1, 1));
        events.Verify(e => e.PublishAsync(It.Is<DocumentExpiring>(x => x.DocumentId == expiring.Id && x.DaysLeft == 7), It.IsAny<CancellationToken>()), Times.Once);
        events.Verify(e => e.PublishAsync(It.Is<DocumentExpired>(x => x.DocumentId == expired.Id), It.IsAny<CancellationToken>()), Times.Once);
        expired.Status.Should().Be(DocumentStatus.Expired);
    }
}
