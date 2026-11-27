using System.Net;
using System.Net.Http.Json;
using PayId.Security.Application;
using PayId.Security.Tests.Support;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Security.Tests.Integration;

public class SecurityEndpointsTests
{
    [Fact]
    public async Task Registering_the_same_device_twice_updates_it()
    {
        var api = await SecurityApi.GetAsync();
        var client = api.CreateClientFor(Guid.NewGuid());

        (await client.PostAsJsonAsync("/api/v1/devices", new { deviceId = "pixel-1", name = "Pixel", platform = "Android" })).StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.PostAsJsonAsync("/api/v1/devices", new { deviceId = "pixel-1", name = "Pixel 7", platform = "Android" })).StatusCode.Should().Be(HttpStatusCode.OK);

        var devices = await client.GetFromJsonAsync<List<DeviceDto>>("/api/v1/devices");
        devices.Should().ContainSingle().Which.Name.Should().Be("Pixel 7");
    }

    [Fact]
    public async Task AccountLocked_is_recorded_once_as_an_incident()
    {
        var api = await SecurityApi.GetAsync();
        var userId = Guid.NewGuid();
        var @event = new AccountLocked(userId, DateTime.UtcNow.AddMinutes(15));

        await api.DeliverAsync(@event);
        await api.DeliverAsync(@event); // reentrega de Kafka

        var incidents = await api.CreateClientFor(userId).GetFromJsonAsync<List<IncidentDto>>("/api/v1/security/incidents");
        incidents.Should().ContainSingle().Which.Type.Should().Be("AccountLocked");
    }

    [Fact]
    public async Task Swagger_document_lists_all_security_endpoints()
    {
        var api = await SecurityApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("/api/v1/devices").And.Contain("/api/v1/devices/{id}").And.Contain("/api/v1/security/incidents");
    }
}
