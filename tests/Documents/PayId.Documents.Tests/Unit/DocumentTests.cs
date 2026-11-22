using PayId.Documents.Domain.Model;
using PayId.Shared.Domain;

namespace PayId.Documents.Tests.Unit;

public class DocumentTests
{
    private static readonly DateTime Now = new(2026, 3, 1, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    [Fact]
    public void Dni_starts_pending_validation_and_other_documents_start_active()
    {
        Document.Register(Guid.NewGuid(), null, DocumentType.DNI, "45678912", null, Today.AddYears(5), Now).Status.Should().Be(DocumentStatus.PendingValidation);
        Document.Register(Guid.NewGuid(), null, DocumentType.Passport, "p1234567", null, Today.AddYears(5), Now).Status.Should().Be(DocumentStatus.Active);
    }

    [Fact]
    public void Invalid_dni_is_rejected()
    {
        var act = () => Document.Register(Guid.NewGuid(), null, DocumentType.DNI, "123", null, null, Now);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("invalid_dni");
    }

    [Fact]
    public void Validation_result_moves_dni_to_active_or_rejected()
    {
        var verified = Document.Register(Guid.NewGuid(), null, DocumentType.DNI, "45678912", null, null, Now);
        verified.MarkValidated();
        verified.Status.Should().Be(DocumentStatus.Active);

        var rejected = Document.Register(Guid.NewGuid(), null, DocumentType.DNI, "45678912", null, null, Now);
        rejected.MarkRejected("No existe");
        rejected.Status.Should().Be(DocumentStatus.Rejected);
        rejected.StatusReason.Should().Be("No existe");
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(0, true)]
    [InlineData(31, false)]
    public void Expiry_alert_window_is_thirty_days(int daysLeft, bool expected)
    {
        var document = Document.Register(Guid.NewGuid(), null, DocumentType.Passport, "P1", null, Today.AddDays(daysLeft), Now);
        document.NeedsExpiryAlert(Today).Should().Be(expected);
    }

    [Fact]
    public void Expiry_alert_is_sent_only_once()
    {
        var document = Document.Register(Guid.NewGuid(), null, DocumentType.Passport, "P1", null, Today.AddDays(10), Now);
        document.MarkExpiryAlertSent(Now);
        document.NeedsExpiryAlert(Today).Should().BeFalse();
    }

    [Fact]
    public void Renewal_requires_an_expiry_date()
    {
        var document = Document.Register(Guid.NewGuid(), null, DocumentType.Other, "X1", null, null, Now);
        var act = () => Renewal.Request(document, null, Now);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("not_renewable");
    }
}
