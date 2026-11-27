using System.Net.Http.Json;
using PayId.Academic.Application;
using PayId.Academic.Tests.Support;
using Reqnroll;

namespace PayId.Academic.Tests.Features;

[Binding]
public sealed class AcademicSteps
{
    private AcademicApiFactory _api = null!;
    private HttpClient _client = null!;
    private HttpResponseMessage? _response;
    private CredentialDto? _credential;

    [BeforeScenario]
    public async Task StartAsync() => _api = await AcademicApi.GetAsync();

    [Given("que soy un egresado autenticado")]
    public void GivenUser() => _client = _api.CreateClientFor(Guid.NewGuid());

    [When("registro el grado {string} con código {string}")]
    public async Task WhenRegister(string degree, string code)
    {
        _response = await _client.PostAsJsonAsync("/api/v1/academic/credentials",
            new { university = "Universidad Peruana de Ciencias Aplicadas", degreeName = degree, degreeType = "Bachelor", diplomaCode = code });
        if (_response.IsSuccessStatusCode) _credential = await _response.Content.ReadFromJsonAsync<CredentialDto>();
    }

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("la credencial queda en estado {string}")]
    public void ThenCredentialStatus(string status) => _credential!.Status.Should().Be(status);
}
