using PayId.Audit.Application;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Audit.Tests.Unit;

public class RecordAuditEntryTests
{
    [Fact]
    public void User_is_extracted_from_UserId_or_OwnerUserId()
    {
        var userId = Guid.NewGuid();
        RecordAuditEntryCommandHandler.ExtractUserId(new PaymentCompleted(Guid.NewGuid(), userId, "TopUp", 1m, "R")).Should().Be(userId);
        RecordAuditEntryCommandHandler.ExtractUserId(new DocumentExpired(Guid.NewGuid(), userId, "DNI", new DateOnly(2026, 1, 1))).Should().Be(userId);
    }
}
