using Moq;
using PayId.Identity.Application.Auth;
using PayId.Identity.Application.Ports.Out;
using PayId.Identity.Domain.Model;
using PayId.Shared.Domain;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Tests.Unit;

public class LoginCommandHandlerTests
{
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);
    private readonly Mock<IUserAccountRepository> _accounts = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<IRefreshTokenStore> _refresh = new();
    private readonly Mock<IEventPublisher> _events = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IClock> _clock = new();
    private readonly UserAccount _account = UserAccount.Register("ana@payid.test", null, "Ana", null, "hash", Now);

    public LoginCommandHandlerTests()
    {
        _clock.Setup(c => c.UtcNow).Returns(Now);
        _accounts.Setup(r => r.FindByIdentifierAsync("ana@payid.test", It.IsAny<CancellationToken>())).ReturnsAsync(_account);
        _hasher.Setup(h => h.Verify("Segura2025", "hash")).Returns(true);
        _tokens.Setup(t => t.CreateAccessToken(It.IsAny<UserAccount>())).Returns(new AccessToken("jwt", 900));
        _tokens.Setup(t => t.CreateRefreshToken()).Returns("refresh");
    }

    private LoginCommandHandler Handler() =>
        new(_accounts.Object, _hasher.Object, _tokens.Object, _refresh.Object, _events.Object, _unitOfWork.Object, _clock.Object);

    [Fact]
    public async Task Valid_credentials_return_tokens()
    {
        var result = await Handler().Handle(new LoginCommand("ana@payid.test", "Segura2025"), default);

        result.AccessToken.Should().Be("jwt");
        result.RefreshToken.Should().Be("refresh");
        _refresh.Verify(s => s.StoreAsync("refresh", _account.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Unknown_user_returns_unauthorized()
    {
        var act = () => Handler().Handle(new LoginCommand("nadie@payid.test", "x"), default);
        await act.Should().ThrowAsync<UnauthorizedException>();
    }

    [Fact]
    public async Task Fifth_failed_attempt_locks_the_account_and_publishes_AccountLocked()
    {
        var handler = Handler();
        for (var i = 0; i < 4; i++)
            await FluentActions.Awaiting(() => handler.Handle(new LoginCommand("ana@payid.test", "mala"), default))
                .Should().ThrowAsync<UnauthorizedException>();

        await FluentActions.Awaiting(() => handler.Handle(new LoginCommand("ana@payid.test", "mala"), default))
            .Should().ThrowAsync<LockedException>();
        _events.Verify(e => e.PublishAsync(It.IsAny<LoginFailed>(), It.IsAny<CancellationToken>()), Times.Exactly(5));
        _events.Verify(e => e.PublishAsync(It.Is<AccountLocked>(a => a.UserId == _account.Id), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Locked_account_rejects_even_correct_password()
    {
        for (var i = 0; i < 5; i++) _account.RegisterFailedLogin(Now);

        var act = () => Handler().Handle(new LoginCommand("ana@payid.test", "Segura2025"), default);

        await act.Should().ThrowAsync<LockedException>();
        _hasher.Verify(h => h.Verify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
}
