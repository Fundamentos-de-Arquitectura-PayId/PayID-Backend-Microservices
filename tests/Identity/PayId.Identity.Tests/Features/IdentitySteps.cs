using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PayId.Identity.Application;
using PayId.Identity.Tests.Support;
using PayId.Shared.Messaging.Contracts;
using Reqnroll;

namespace PayId.Identity.Tests.Features;

/// <summary>Pasos BDD de US1, US3, US16 y US22 contra la API real (MySQL en contenedor).</summary>
[Binding]
public sealed class IdentitySteps
{
    private IdentityApiFactory _api = null!;
    private HttpClient _client = null!;
    private string? _email;
    private string? _phone;
    private UserDto? _user;
    private HttpResponseMessage? _response;
    private IdentityValidationDto? _validation;

    [BeforeScenario]
    public async Task StartAsync()
    {
        _api = await IdentityApi.GetAsync();
        _client = _api.CreateClient();
    }

    [Given("que no existe una cuenta con un correo nuevo")]
    public void GivenNewEmail() => _email = IdentityApi.UniqueEmail();

    [Given("que no existe una cuenta con un celular nuevo")]
    public void GivenNewPhone() => _phone = "+519" + Random.Shared.NextInt64(10_000_000, 99_999_999);

    [Given("que ya existe una cuenta con un correo registrado")]
    public async Task GivenExistingEmail()
    {
        _email = IdentityApi.UniqueEmail();
        await IdentityApi.RegisterAsync(_client, _email);
    }

    [Given("que existe una cuenta registrada con la contraseña {string}")]
    public async Task GivenRegisteredAccount(string password)
    {
        _email = IdentityApi.UniqueEmail();
        _user = await IdentityApi.RegisterAsync(_client, _email, password);
    }

    [When("me registro con ese correo y la contraseña {string}")]
    public async Task WhenRegisterWithEmail(string password)
    {
        _response = await _client.PostAsJsonAsync("/api/v1/users", new { email = _email, fullName = "Ana Torres", password });
        if (_response.IsSuccessStatusCode) _user = await _response.Content.ReadFromJsonAsync<UserDto>();
    }

    [When("me registro con ese celular y la contraseña {string}")]
    public async Task WhenRegisterWithPhone(string password) =>
        _response = await _client.PostAsJsonAsync("/api/v1/users", new { phone = _phone, fullName = "Ana Torres", password });

    [When("inicio sesión con la contraseña {string}")]
    public async Task WhenLogin(string password) =>
        _response = await _client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = _email, password });

    [When("inicio sesión {int} veces con la contraseña {string}")]
    public async Task WhenLoginTimes(int times, string password)
    {
        for (var i = 0; i < times; i++) await WhenLogin(password);
    }

    [When("consulto una validación de identidad sin token")]
    public async Task WhenGetValidationWithoutToken() =>
        _response = await _api.CreateClient().GetAsync($"/api/v1/identity/validations/{Guid.NewGuid()}");

    [When("solicito la validación del DNI {string}")]
    public async Task WhenRequestValidation(string dni)
    {
        var client = _api.CreateClientFor(_user!.Id);
        _response = await client.PostAsJsonAsync("/api/v1/identity/validations", new { dni });
        _validation = await _response.Content.ReadFromJsonAsync<IdentityValidationDto>();
    }

    [When("el servicio de Documentos publica DocumentRegistered de tipo {string} con número {string}")]
    public Task WhenDocumentRegistered(string type, string number) =>
        _api.DeliverAsync(new DocumentRegistered(Guid.NewGuid(), _user!.Id, null, type, number, null));

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("recibo un access token y un refresh token")]
    public async Task ThenTokens()
    {
        var tokens = await _response!.Content.ReadFromJsonAsync<AuthTokensDto>();
        tokens!.AccessToken.Should().NotBeNullOrWhiteSpace();
        tokens.RefreshToken.Should().NotBeNullOrWhiteSpace();
        tokens.TokenType.Should().Be("Bearer");
    }

    [Then("el estado de la validación es {string}")]
    public void ThenValidationStatus(string status) => _validation!.Status.Should().Be(status);

    [Then("al consultar la validación su estado sigue siendo {string}")]
    public async Task ThenQueriedStatus(string status)
    {
        var client = _api.CreateClientFor(_user!.Id);
        var current = await client.GetFromJsonAsync<IdentityValidationDto>($"/api/v1/identity/validations/{_validation!.Id}");
        current!.Status.Should().Be(status);
    }

    [Then("se publica el evento UserRegistered de mi cuenta")]
    public async Task ThenUserRegistered() =>
        (await _api.PublishedAsync<UserRegistered>()).Should().Contain(e => e.UserId == _user!.Id);

    [Then("se publica el evento AccountLocked de mi cuenta")]
    public async Task ThenAccountLocked() =>
        (await _api.PublishedAsync<AccountLocked>()).Should().Contain(e => e.UserId == _user!.Id);

    [Then("se publica el evento IdentityValidated de mi cuenta")]
    public async Task ThenIdentityValidated() =>
        (await _api.PublishedAsync<IdentityValidated>()).Should().Contain(e => e.UserId == _user!.Id);
}
