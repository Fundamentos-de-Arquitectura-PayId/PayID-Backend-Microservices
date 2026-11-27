using PayId.Notifications.Application;
using PayId.Notifications.Domain.Model;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Notifications.Tests.Unit;

public class NotificationTemplatesTests
{
    [Fact]
    public void DocumentExpiring_produces_a_document_alert_with_days_left()
    {
        var content = NotificationTemplates.From(new DocumentExpiring(Guid.NewGuid(), Guid.NewGuid(), "Passport", new DateOnly(2026, 12, 31), 10));

        content!.Category.Should().Be(NotificationCategory.Document);
        content.Message.Should().Contain("pasaporte").And.Contain("10 días").And.Contain("31/12/2026");
    }

    [Fact]
    public void PaymentCompleted_formats_amount_in_soles()
    {
        var content = NotificationTemplates.From(new PaymentCompleted(Guid.NewGuid(), Guid.NewGuid(), "TransportTopUp", 20m, "OP-123"));
        content!.Message.Should().Contain("S/ 20.00").And.Contain("OP-123");
    }

    [Fact]
    public void Events_without_template_are_ignored() =>
        NotificationTemplates.From(new BalanceUpdated(Guid.NewGuid(), "WALLET", 10m)).Should().BeNull();
}
