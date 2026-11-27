using System.Net.Http.Json;
using PayId.Security.Application;
using PayId.Security.Tests.Support;
using PayId.Shared.Messaging.Contracts;
using Reqnroll;

namespace PayId.Security.Tests.Features;

[Binding]
public sealed class SecuritySteps
{
    private SecurityApiFactory _api = null!;
    private HttpClient _client = null!;
    private Guid _userId;
    private HttpResponseMessage? _response;
    private DeviceDto? _device;

    [BeforeScenario]
    public async Task StartAsync() => _api = await SecurityApi.GetAsync();

    [Given("que soy un usuario autenticado en Seguridad")]
    public void GivenUser()
    {
        _userId = Guid.NewGuid();
        _client = _api.CreateClientFor(_userId);
    }

    [Given("registro el dispositivo {string} con plataforma {string}")]
    [When("registro el dispositivo {string} con plataforma {string}")]
    public async Task RegisterDevice(string deviceId, string platform)
    {
        _response = await _client.PostAsJsonAsync("/api/v1/devices", new { deviceId, name = deviceId, platform });
        if (_response.IsSuccessStatusCode) _device = await _response.Content.ReadFromJsonAsync<DeviceDto>();
    }

    [Given("tengo {int} dispositivos registrados")]
    public async Task GivenDevices(int count)
    {
        for (var i = 0; i < count; i++) await RegisterDevice($"device-{i}", "Android");
    }

    [When("revoco el dispositivo")]
    public async Task WhenRevoke() => _response = await _client.DeleteAsync($"/api/v1/devices/{_device!.Id}");

    [When("Identidad publica AccountLocked para mi cuenta")]
    public Task WhenAccountLocked() => _api.DeliverAsync(new AccountLocked(_userId, DateTime.UtcNow.AddMinutes(15)));

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("mis dispositivos activos son {int}")]
    public async Task ThenDeviceCount(int count) =>
        (await _client.GetFromJsonAsync<List<DeviceDto>>("/api/v1/devices")).Should().HaveCount(count);

    [Then("mis incidentes incluyen {string}")]
    public async Task ThenIncident(string type) =>
        (await _client.GetFromJsonAsync<List<IncidentDto>>("/api/v1/security/incidents")).Should().Contain(i => i.Type == type);
}
