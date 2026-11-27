using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;

namespace PayId.Payments.Tests.Unit;

public class DomainTests
{
    [Fact]
    public void Wallet_debit_without_funds_is_rejected()
    {
        var wallet = Wallet.Open(Guid.NewGuid(), DateTime.UtcNow);
        wallet.Credit(10m);
        FluentActions.Invoking(() => wallet.Debit(10.01m)).Should().Throw<DomainException>().Which.Code.Should().Be("insufficient_funds");
        wallet.Balance.Should().Be(10m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.001)]
    public void Invalid_amounts_are_rejected(decimal amount) =>
        FluentActions.Invoking(() => Wallet.Open(Guid.NewGuid(), DateTime.UtcNow).Credit(amount)).Should().Throw<DomainException>();

    [Theory]
    [InlineData(0.5)]
    [InlineData(500.01)]
    public void Transport_top_up_limits_are_enforced(decimal amount) =>
        FluentActions.Invoking(() => Payment.Request(Guid.NewGuid(), PaymentType.TransportTopUp, PaymentMethod.Wallet, amount, "k1", null, DateTime.UtcNow))
            .Should().Throw<DomainException>().Which.Code.Should().Be("amount_out_of_range");

    [Fact]
    public void Payment_cannot_be_completed_twice()
    {
        var payment = Payment.Request(Guid.NewGuid(), PaymentType.TransportTopUp, PaymentMethod.Wallet, 20m, "k1", null, DateTime.UtcNow);
        payment.Complete("REF", DateTime.UtcNow);
        FluentActions.Invoking(() => payment.Reject("x", DateTime.UtcNow)).Should().Throw<DomainException>();
    }

    [Fact]
    public void Paid_debt_cannot_be_paid_again()
    {
        var userId = Guid.NewGuid();
        var debt = Debt.Import(Guid.NewGuid(), userId, "SAT", "Papeleta", 85m, DateOnly.FromDateTime(DateTime.UtcNow));
        debt.MarkPaid(Guid.NewGuid());
        FluentActions.Invoking(() => debt.EnsurePayableBy(userId)).Should().Throw<ConflictException>();
    }
}
