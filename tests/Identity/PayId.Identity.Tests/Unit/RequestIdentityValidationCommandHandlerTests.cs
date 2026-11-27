using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Application.Validations;
using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Tests.Unit;

public class RequestIdentityValidationCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IIdentityValidationRepository> _validations = new();
    private readonly Mock<IReniecGateway> _reniec = new();
    private readonly Mock<IEventPublisher> _events = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IClock> _clock = new();
    private readonly UserAccount _account = UserAccount.Register("ana@payid.test", null, "Ana", null, "hash", DateTime.UtcNow);

    private RequestIdentityValidationCommandHandler Handler()
    {
        _clock.Setup(c => c.UtcNow).Returns(DateTime.UtcNow);
        _accounts.Setup(r => r.FindByIdAsync(_account.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_account);
        var processor = new ReniecValidationProcessor(_reniec.Object, _events.Object, _clock.Object, NullLogger<ReniecValidationProcessor>.Instance);
        return new(_accounts.Object, _validations.Object, processor, _events.Object, _unitOfWork.Object, _clock.Object);
    }

    [Fact]
    public async Task Dni_found_in_reniec_verifies_identity()
    {
        _reniec.Setup(r => r.VerifyAsync("45678912", It.IsAny<CancellationToken>())).ReturnsAsync(new ReniecResult(true, "ANA", null));

        var result = await Handler().Handle(new RequestIdentityValidationCommand(_account.Id, "45678912", null), default);

        result.Status.Should().Be("Verified");
        _account.IdentityVerified.Should().BeTrue();
        _events.Verify(e => e.PublishAsync(It.IsAny<IdentityValidated>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Dni_not_found_rejects_validation()
    {
        _reniec.Setup(r => r.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReniecResult(false, null, "No existe"));

        var result = await Handler().Handle(new RequestIdentityValidationCommand(_account.Id, "99000000", null), default);

        result.Status.Should().Be("Rejected");
        _events.Verify(e => e.PublishAsync(It.IsAny<IdentityValidationRejected>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Reniec_unavailable_leaves_validation_pending()
    {
        _reniec.Setup(r => r.VerifyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ReniecUnavailableException("timeout"));

        var result = await Handler().Handle(new RequestIdentityValidationCommand(_account.Id, "45678912", null), default);

        result.Status.Should().Be("Pending");
        _account.IdentityVerified.Should().BeFalse();
        _events.Verify(e => e.PublishAsync(It.IsAny<IdentityValidated>(), It.IsAny<CancellationToken>()), Times.Never);
        _events.Verify(e => e.PublishAsync(It.IsAny<DniValidationRequested>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
