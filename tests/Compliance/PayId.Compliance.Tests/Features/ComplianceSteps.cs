using System.Net.Http.Json;
using PayId.Compliance.Application;
using PayId.Compliance.Tests.Support;
using Reqnroll;

namespace PayId.Compliance.Tests.Features;

[Binding]
public sealed class ComplianceSteps
{
    private ComplianceApiFactory _api = null!;
    private HttpClient _client = null!;
    private HttpResponseMessage? _response;

    [BeforeScenario]
    public async Task StartAsync() => _api = await ComplianceApi.GetAsync();

    [Given("que soy un usuario autenticado en Compliance")]
    public void GivenUser() => _client = _api.CreateClientFor(Guid.NewGuid());

    [Given("otorgo el consentimiento {string} versión {string}")]
    [When("otorgo el consentimiento {string} versión {string}")]
    public async Task Grant(string type, string version) =>
        _response = await _client.PutAsJsonAsync($"/api/v1/compliance/consents/{type}", new { granted = true, version });

    [When("revoco el consentimiento {string} versión {string}")]
    public async Task Revoke(string type, string version) =>
        _response = await _client.PutAsJsonAsync($"/api/v1/compliance/consents/{type}", new { granted = false, version });

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("el consentimiento {string} figura como otorgado")]
    public async Task ThenGranted(string type) =>
        (await _client.GetFromJsonAsync<List<ConsentDto>>("/api/v1/compliance/consents"))!.Single(c => c.Type == type).Granted.Should().BeTrue();

    [Then("el consentimiento {string} figura como no otorgado")]
    public async Task ThenNotGranted(string type) =>
        (await _client.GetFromJsonAsync<List<ConsentDto>>("/api/v1/compliance/consents"))!.Single(c => c.Type == type).Granted.Should().BeFalse();
}
