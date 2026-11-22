using System.Net;
using System.Net.Http.Json;
using PayId.Shared.Messaging.Contracts;
using PayId.Users.Application;
using PayId.Users.Tests.Support;

namespace PayId.Users.Tests.Integration;

public class UsersEndpointsTests
{
    [Fact]
    public async Task UserRegistered_creates_the_profile_and_it_can_be_updated()
    {
        var api = await UsersApi.GetAsync();
        var userId = Guid.NewGuid();
        await api.DeliverAsync(new UserRegistered(userId, "ana@payid.test", null, "Ana Torres"));
        var client = api.CreateClientFor(userId);

        (await client.GetFromJsonAsync<UserProfileDto>($"/api/v1/users/{userId}/profile"))!.Email.Should().Be("ana@payid.test");
        var updated = await client.PutAsJsonAsync($"/api/v1/users/{userId}/profile", new { fullName = "Ana Torres Quispe", address = "Lima" });

        updated.StatusCode.Should().Be(HttpStatusCode.OK);
        (await updated.Content.ReadFromJsonAsync<UserProfileDto>())!.FullName.Should().Be("Ana Torres Quispe");
    }

    [Fact]
    public async Task Pin_can_be_set_and_weak_pins_are_rejected()
    {
        var api = await UsersApi.GetAsync();
        var userId = Guid.NewGuid();
        await api.DeliverAsync(new UserRegistered(userId, null, "+51911111111", "Ana"));
        var client = api.CreateClientFor(userId);

        (await client.PutAsJsonAsync($"/api/v1/users/{userId}/pin", new { newPin = "1234" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PutAsJsonAsync($"/api/v1/users/{userId}/pin", new { newPin = "4826" })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.GetFromJsonAsync<UserProfileDto>($"/api/v1/users/{userId}/profile"))!.HasPin.Should().BeTrue();
    }

    [Fact]
    public async Task Swagger_document_lists_all_users_endpoints()
    {
        var api = await UsersApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("/api/v1/users/{id}/profile").And.Contain("/api/v1/users/{id}/pin")
            .And.Contain("/api/v1/profiles").And.Contain("/api/v1/profiles/{id}");
    }
}
