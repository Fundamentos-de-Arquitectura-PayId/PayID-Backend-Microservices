using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;

namespace PayId.Identity.Tests.Unit;

public class UserAccountTests
{
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    private static UserAccount NewAccount() => UserAccount.Register("ana@payid.test", null, "Ana", null, "hash", Now);

    [Fact]
    public void Register_without_email_and_phone_is_rejected()
    {
        var act = () => UserAccount.Register(null, " ", "Ana", null, "hash", Now);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("contact_required");
    }

    [Fact]
    public void Register_with_phone_only_is_allowed()
    {
        var account = UserAccount.Register(null, "+51987654321", "Ana", null, "hash", Now);
        account.Phone.Should().Be("+51987654321");
        account.Email.Should().BeNull();
    }

    [Fact]
    public void Account_is_locked_after_five_failed_attempts()
    {
        var account = NewAccount();
        for (var i = 0; i < 4; i++) account.RegisterFailedLogin(Now).Should().Be(FailedLoginOutcome.Failed);

        account.RegisterFailedLogin(Now).Should().Be(FailedLoginOutcome.Locked);
        account.IsLockedOut(Now.AddMinutes(14)).Should().BeTrue();
        account.LockoutEndUtc.Should().Be(Now.AddMinutes(15));
    }

    [Fact]
    public void Lockout_expires_after_fifteen_minutes_and_counter_restarts()
    {
        var account = NewAccount();
        for (var i = 0; i < 5; i++) account.RegisterFailedLogin(Now);

        var later = Now.AddMinutes(15);
        account.IsLockedOut(later).Should().BeFalse();
        account.RegisterFailedLogin(later).Should().Be(FailedLoginOutcome.Failed);
        account.FailedLoginAttempts.Should().Be(1);
    }

    [Fact]
    public void Successful_login_resets_failed_attempts()
    {
        var account = NewAccount();
        account.RegisterFailedLogin(Now);
        account.RegisterSuccessfulLogin();
        account.FailedLoginAttempts.Should().Be(0);
    }
}
