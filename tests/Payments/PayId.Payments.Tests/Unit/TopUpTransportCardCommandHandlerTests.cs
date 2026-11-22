using Moq;
using PayId.Payments.Application.Ports.Out;
using PayId.Payments.Application.Services;
using PayId.Payments.Application.UseCases;
using PayId.Payments.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Tests.Unit;

public class TopUpTransportCardCommandHandlerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Mock<IPaymentRepository> _payments = new();
    private readonly Mock<ITransportCardRepository> _cards = new();
    private readonly Mock<IWalletRepository> _wallets = new();
    private readonly Mock<ITransportOperatorGateway> _operator = new();
    private readonly Mock<IPaymentGateway> _gateway = new();
    private readonly Mock<IEventPublisher> _events = new();
    private readonly Mock<IClock> _clock = new();
    private readonly TransportCard _card;
    private readonly Wallet _wallet;

    public TopUpTransportCardCommandHandlerTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(DateTime.UtcNow);
        _card = TransportCard.Link(_userId, "1234567890", TransportOperator.Metropolitano, null, DateTime.UtcNow);
        _wallet = Wallet.Open(_userId, DateTime.UtcNow);
        _wallet.Credit(50m);
        _cards.Setup(c => c.FindAsync(_card.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_card);
        _wallets.Setup(w => w.FindByUserAsync(_userId, It.IsAny<CancellationToken>())).ReturnsAsync(_wallet);
        _operator.Setup(o => o.RechargeAsync(It.IsAny<Guid>(), It.IsAny<TransportOperator>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("OP-1");
    }

    private TopUpTransportCardCommandHandler Handler() =>
        new(_payments.Object, _cards.Object, Mock.Of<ILedgerRepository>(), _operator.Object,
            new PaymentProcessor(_gateway.Object, _wallets.Object, _events.Object, _clock.Object), _events.Object, Mock.Of<IUnitOfWork>(), _clock.Object);

    [Fact]
    public async Task Wallet_top_up_debits_wallet_and_recharges_card()
    {
        var result = await Handler().Handle(new TopUpTransportCardCommand(_userId, "k1", _card.Id, 20m, PaymentMethod.Wallet, null), default);

        result.Payment.Status.Should().Be("Completed");
        _wallet.Balance.Should().Be(30m);
        _card.Balance.Should().Be(20m);
        _events.Verify(e => e.PublishAsync(It.IsAny<PaymentCompleted>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Same_idempotency_key_returns_previous_payment_without_charging()
    {
        var previous = Payment.Request(_userId, PaymentType.TransportTopUp, PaymentMethod.Wallet, 20m, "k1", _card.Id, DateTime.UtcNow);
        _payments.Setup(p => p.FindByIdempotencyKeyAsync(_userId, "k1", It.IsAny<CancellationToken>())).ReturnsAsync(previous);

        var result = await Handler().Handle(new TopUpTransportCardCommand(_userId, "k1", _card.Id, 20m, PaymentMethod.Wallet, null), default);

        result.Replayed.Should().BeTrue();
        result.Payment.Id.Should().Be(previous.Id);
        _wallet.Balance.Should().Be(50m);
        _operator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Operator_failure_refunds_the_wallet_and_rejects_the_payment()
    {
        _operator.Setup(o => o.RechargeAsync(It.IsAny<Guid>(), It.IsAny<TransportOperator>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ExternalServiceUnavailableException("caído"));

        var result = await Handler().Handle(new TopUpTransportCardCommand(_userId, "k2", _card.Id, 20m, PaymentMethod.Wallet, null), default);

        result.Payment.Status.Should().Be("Rejected");
        _wallet.Balance.Should().Be(50m, "la saga devuelve el monto debitado");
        _card.Balance.Should().Be(0m);
        _events.Verify(e => e.PublishAsync(It.IsAny<PaymentRejected>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Card_declined_by_gateway_rejects_the_payment()
    {
        _gateway.Setup(g => g.ChargeAsync(It.IsAny<Guid>(), 20m, "tok_declined", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GatewayChargeResult(false, null, "Rechazada"));

        var result = await Handler().Handle(new TopUpTransportCardCommand(_userId, "k3", _card.Id, 20m, PaymentMethod.Card, "tok_declined"), default);

        result.Payment.Status.Should().Be("Rejected");
        result.Payment.FailureReason.Should().Be("Rechazada");
        _operator.VerifyNoOtherCalls();
    }
}
