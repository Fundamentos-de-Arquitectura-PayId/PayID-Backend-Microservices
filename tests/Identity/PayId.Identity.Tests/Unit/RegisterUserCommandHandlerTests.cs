using Moq;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Application.Users;
using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Tests.Unit;

public class RegisterUserCommandHandlerTests
{
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IEventPublisher> _events = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IClock> _clock = new();

    private RegisterUserCommandHandler Handler()
    {
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hash");
        _clock.Setup(c => c.UtcNow).Returns(DateTime.UtcNow);
        return new(_accounts.Object, _hasher.Object, _events.Object, _unitOfWork.Object, _clock.Object);
    }

    [Fact]
    public async Task Registers_account_and_publishes_UserRegistered()
    {
        var result = await Handler().Handle(new RegisterUserCommand("Ana@PayId.test", null, "Ana Torres", null, "Segura2025"), default);

        result.Email.Should().Be("ana@payid.test");
        _accounts.Verify(r => r.Add(It.IsAny<UserAccount>()), Times.Once);
        _events.Verify(e => e.PublishAsync(It.Is<UserRegistered>(u => u.UserId == result.Id), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Duplicate_contact_returns_conflict()
    {
        _accounts.Setup(r => r.ExistsAsync("ana@payid.test", null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => Handler().Handle(new RegisterUserCommand("ana@payid.test", null, "Ana", null, "Segura2025"), default);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Theory]
    [InlineData("corta1")]
    [InlineData("solamenteletras")]
    [InlineData("12345678")]
    public async Task Weak_passwords_are_rejected(string password)
    {
        var act = () => Handler().Handle(new RegisterUserCommand("ana@payid.test", null, "Ana", null, password), default);
        await act.Should().ThrowAsync<DomainException>().Where(e => e.Code == "weak_password");
    }
}
