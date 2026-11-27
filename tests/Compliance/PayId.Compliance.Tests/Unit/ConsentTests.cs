using PayId.Compliance.Domain.Model;
using PayId.Shared.Domain;

namespace PayId.Compliance.Tests.Unit;

public class ConsentTests
{
    [Fact]
    public void Mandatory_consents_cannot_be_revoked()
    {
        var consent = Consent.Record(Guid.NewGuid(), ConsentType.PrivacyPolicy, true, "2026-01", DateTime.UtcNow);
        FluentActions.Invoking(() => consent.Change(false, "2026-01", DateTime.UtcNow))
            .Should().Throw<DomainException>().Which.Code.Should().Be("mandatory_consent");
    }

    [Fact]
    public void Optional_consents_can_be_revoked()
    {
        var consent = Consent.Record(Guid.NewGuid(), ConsentType.Marketing, true, "2026-01", DateTime.UtcNow);
        consent.Change(false, "2026-02", DateTime.UtcNow);
        consent.Granted.Should().BeFalse();
        consent.Version.Should().Be("2026-02");
    }
}
