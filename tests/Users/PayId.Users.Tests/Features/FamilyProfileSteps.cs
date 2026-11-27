using System.Net.Http.Json;
using PayId.Users.Application;
using PayId.Users.Tests.Support;
using Reqnroll;

namespace PayId.Users.Tests.Features;

[Binding]
public sealed class FamilyProfileSteps
{
    private UsersApiFactory _api = null!;
    private HttpClient _client = null!;
    private HttpResponseMessage? _response;
    private FamilyProfileDto? _profile;

    [BeforeScenario]
    public async Task StartAsync() => _api = await UsersApi.GetAsync();

    [Given("que soy un titular autenticado")]
    public void GivenOwner() => _client = _api.CreateClientFor(Guid.NewGuid());

    [Given("agrego el perfil de {string} con parentesco {string} nacida el {string}")]
    [When("agrego el perfil de {string} con parentesco {string} nacida el {string}")]
    public async Task AddProfile(string name, string relationship, string birthDate)
    {
        _response = await _client.PostAsJsonAsync("/api/v1/profiles", new { fullName = name, relationship, birthDate });
        if (_response.IsSuccessStatusCode) _profile = await _response.Content.ReadFromJsonAsync<FamilyProfileDto>();
    }

    [Given("tengo {int} perfiles familiares registrados")]
    public async Task GivenProfiles(int count)
    {
        for (var i = 0; i < count; i++) await AddProfile($"Perfil {i}", "Other", "2001-01-01");
    }

    [When("cambio el nombre del perfil a {string}")]
    public async Task WhenRename(string name) =>
        _response = await _client.PutAsJsonAsync($"/api/v1/profiles/{_profile!.Id}",
            new { fullName = name, relationship = _profile.Relationship, birthDate = _profile.BirthDate.ToString("yyyy-MM-dd") });

    [When("elimino el perfil")]
    public async Task WhenDelete() => _response = await _client.DeleteAsync($"/api/v1/profiles/{_profile!.Id}");

    [When("otro titular consulta ese perfil")]
    public async Task WhenOtherOwner() => _response = await _api.CreateClientFor(Guid.NewGuid()).GetAsync($"/api/v1/profiles/{_profile!.Id}");

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("al listar mis perfiles familiares aparece {string}")]
    public async Task ThenListed(string name) =>
        (await _client.GetFromJsonAsync<List<FamilyProfileDto>>("/api/v1/profiles")).Should().Contain(p => p.FullName == name);

    [Then("al listar mis perfiles familiares no aparece {string}")]
    public async Task ThenNotListed(string name) =>
        (await _client.GetFromJsonAsync<List<FamilyProfileDto>>("/api/v1/profiles")).Should().NotContain(p => p.FullName == name);
}
