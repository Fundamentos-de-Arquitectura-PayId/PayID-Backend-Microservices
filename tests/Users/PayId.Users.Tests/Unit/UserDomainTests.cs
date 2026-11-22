using PayId.Shared.Domain;
using PayId.Users.Domain.Model;

namespace PayId.Users.Tests.Unit;

public class UserDomainTests
{
    private static readonly DateTime Now = new(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("123")]
    [InlineData("1234567")]
    [InlineData("12a4")]
    public void Pin_must_have_four_to_six_digits(string pin) =>
        FluentActions.Invoking(() => UserProfile.EnsureValidPin(pin)).Should().Throw<DomainException>().Which.Code.Should().Be("invalid_pin");

    [Theory]
    [InlineData("1111")]
    [InlineData("1234")]
    [InlineData("987654")]
    public void Predictable_pins_are_rejected(string pin) =>
        FluentActions.Invoking(() => UserProfile.EnsureValidPin(pin)).Should().Throw<DomainException>().Which.Code.Should().Be("weak_pin");

    [Fact]
    public void Sixth_family_profile_is_rejected()
    {
        var act = () => FamilyProfile.Create(Guid.NewGuid(), "Lucía", Relationship.Child, new DateOnly(2015, 1, 1), null, 5, Now);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("profile_limit");
    }

    [Fact]
    public void Family_profile_with_future_birth_date_is_rejected()
    {
        var act = () => FamilyProfile.Create(Guid.NewGuid(), "Lucía", Relationship.Child, new DateOnly(2030, 1, 1), null, 0, Now);
        act.Should().Throw<DomainException>().Which.Code.Should().Be("invalid_birth_date");
    }
}
