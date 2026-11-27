using Moq;
using PayId.Shared.Domain;
using PayId.Users.Application.Profiles;
using PayId.Users.Domain.Model;
using PayId.Users.Domain.Repositories;

namespace PayId.Users.Tests.Unit;

public class ChangePinCommandHandlerTests
{
    private readonly Mock<IUserProfileRepository> _profiles = new();
    private readonly Mock<IPinHasher> _hasher = new();
    private readonly Mock<IClock> _clock = new();
    private readonly UserProfile _profile = UserProfile.Create(Guid.NewGuid(), "Ana", null, null, DateTime.UtcNow);

    private ChangePinCommandHandler Handler()
    {
        _profiles.Setup(r => r.FindAsync(_profile.UserId, It.IsAny<CancellationToken>())).ReturnsAsync(_profile);
        _hasher.Setup(h => h.Hash(It.IsAny<string>())).Returns<string>(p => "hash-" + p);
        _hasher.Setup(h => h.Verify(It.IsAny<string>(), It.IsAny<string>())).Returns<string, string>((p, h) => h == "hash-" + p);
        return new(_profiles.Object, _hasher.Object, Mock.Of<IUnitOfWork>(), _clock.Object);
    }

    [Fact]
    public async Task First_pin_is_stored_hashed()
    {
        await Handler().Handle(new ChangePinCommand(_profile.UserId, _profile.UserId, null, "4826"), default);
        _profile.PinHash.Should().Be("hash-4826");
    }

    [Fact]
    public async Task Changing_pin_requires_the_current_pin()
    {
        var handler = Handler();
        await handler.Handle(new ChangePinCommand(_profile.UserId, _profile.UserId, null, "4826"), default);

        await FluentActions.Awaiting(() => handler.Handle(new ChangePinCommand(_profile.UserId, _profile.UserId, "0000", "7391"), default))
            .Should().ThrowAsync<UnauthorizedException>();
        await handler.Handle(new ChangePinCommand(_profile.UserId, _profile.UserId, "4826", "7391"), default);
        _profile.PinHash.Should().Be("hash-7391");
    }

    [Fact]
    public async Task Cannot_change_another_users_pin()
    {
        var act = () => Handler().Handle(new ChangePinCommand(_profile.UserId, Guid.NewGuid(), null, "4826"), default);
        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
