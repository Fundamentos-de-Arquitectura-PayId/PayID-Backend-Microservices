using Moq;
using PayId.Academic.Application;
using PayId.Academic.Domain.Model;
using PayId.Academic.Domain.Repositories;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Academic.Tests.Unit;

public class RegisterCredentialCommandHandlerTests
{
    private readonly Mock<ISuneduGateway> _sunedu = new();
    private readonly Mock<IEventPublisher> _events = new();

    private RegisterCredentialCommandHandler Handler()
    {
        var clock = new Mock<IClock>();
        clock.Setup(c => c.UtcNow).Returns(DateTime.UtcNow);
        return new(Mock.Of<ICredentialRepository>(), _sunedu.Object, _events.Object, Mock.Of<IUnitOfWork>(), clock.Object);
    }

    [Fact]
    public async Task Found_in_sunedu_is_verified_and_publishes_event()
    {
        _sunedu.Setup(s => s.VerifyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync(new SuneduResult(true, null));
        var result = await Handler().Handle(new RegisterCredentialCommand(Guid.NewGuid(), "UPC", "Bachiller", DegreeType.Bachelor, "upc-1"), default);
        result.Status.Should().Be("Verified");
        result.DiplomaCode.Should().Be("UPC-1");
        _events.Verify(e => e.PublishAsync(It.Is<AcademicCredentialVerified>(a => a.Status == "Verified"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Sunedu_unavailable_keeps_the_credential_pending()
    {
        _sunedu.Setup(s => s.VerifyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).ThrowsAsync(new SuneduUnavailableException("caído"));
        var result = await Handler().Handle(new RegisterCredentialCommand(Guid.NewGuid(), "UPC", "Bachiller", DegreeType.Bachelor, "c-1"), default);
        result.Status.Should().Be("Pending");
        _events.VerifyNoOtherCalls();
    }
}
