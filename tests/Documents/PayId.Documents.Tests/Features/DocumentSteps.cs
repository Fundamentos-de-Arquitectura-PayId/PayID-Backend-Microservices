using System.Net.Http.Json;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using PayId.Documents.Application;
using PayId.Documents.Application.Commands;
using PayId.Documents.Tests.Support;
using PayId.Shared.Messaging.Contracts;
using Reqnroll;

namespace PayId.Documents.Tests.Features;

[Binding]
public sealed class DocumentSteps
{
    private DocumentsApiFactory _api = null!;
    private HttpClient _client = null!;
    private Guid _userId;
    private HttpResponseMessage? _response;
    private DocumentDto? _document;
    private RenewalDto? _renewal;

    [BeforeScenario]
    public async Task StartAsync() => _api = await DocumentsApi.GetAsync();

    [Given("que soy un usuario autenticado")]
    public void GivenAuthenticated()
    {
        _userId = Guid.NewGuid();
        _client = _api.CreateClientFor(_userId);
    }

    [Given("registro un documento {string} con número {string} que vence en {int} días")]
    [When("registro un documento {string} con número {string} que vence en {int} días")]
    public async Task RegisterDocument(string type, string number, int days)
    {
        var expiry = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days);
        _response = await _client.PostAsJsonAsync("/api/v1/documents", new { type, number, expiryDate = expiry.ToString("yyyy-MM-dd") });
        if (_response.IsSuccessStatusCode) _document = await _response.Content.ReadFromJsonAsync<DocumentDto>();
    }

    [When("consulto mis documentos sin token")]
    public async Task WhenListWithoutToken() => _response = await _api.CreateClient().GetAsync("/api/v1/documents");

    [When("Identidad publica IdentityValidated para el documento")]
    public Task WhenIdentityValidated() =>
        _api.DeliverAsync(new IdentityValidated(Guid.NewGuid(), _userId, _document!.Number, _document.Id));

    [When("Identidad publica IdentityValidationRejected para el documento")]
    public Task WhenIdentityRejected() =>
        _api.DeliverAsync(new IdentityValidationRejected(Guid.NewGuid(), _userId, _document!.Number, _document.Id, "El DNI no figura en RENIEC."));

    [Given("solicito la renovación del documento")]
    [When("solicito la renovación del documento")]
    public async Task RequestRenewal()
    {
        _response = await _client.PostAsJsonAsync($"/api/v1/documents/{_document!.Id}/renewals", new { notes = "Vence pronto" });
        if (_response.IsSuccessStatusCode) _renewal = await _response.Content.ReadFromJsonAsync<RenewalDto>();
    }

    [When("se ejecuta la revisión de vencimientos")]
    public async Task WhenScan()
    {
        using var scope = _api.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new ScanDocumentExpirationsCommand());
    }

    [When("descargo el paquete sin conexión")]
    public async Task WhenOfflinePackage() => _response = await _client.GetAsync("/api/v1/documents/offline-package");

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("el documento queda en estado {string}")]
    public void ThenDocumentStatus(string status) => _document!.Status.Should().Be(status);

    [Then("al listar mis documentos aparece el número {string}")]
    public async Task ThenListed(string number) =>
        (await _client.GetFromJsonAsync<List<DocumentDto>>("/api/v1/documents")).Should().Contain(d => d.Number == number);

    [Then("al consultar el documento su estado es {string}")]
    public async Task ThenQueriedStatus(string status) =>
        (await _client.GetFromJsonAsync<DocumentDto>($"/api/v1/documents/{_document!.Id}"))!.Status.Should().Be(status);

    [Then("se publica el evento DocumentRegistered del documento")]
    public async Task ThenDocumentRegistered() =>
        (await _api.PublishedAsync<DocumentRegistered>()).Should().Contain(e => e.DocumentId == _document!.Id);

    [Then("la renovación queda en estado {string}")]
    public void ThenRenewalStatus(string status) => _renewal!.Status.Should().Be(status);

    [Then("se publica el evento RenewalStatusChanged del documento")]
    public async Task ThenRenewalChanged() =>
        (await _api.PublishedAsync<RenewalStatusChanged>()).Should().Contain(e => e.DocumentId == _document!.Id);

    [Then("se publica el evento DocumentExpiring del documento con {int} días restantes")]
    public async Task ThenExpiring(int days) =>
        (await _api.PublishedAsync<DocumentExpiring>()).Should().Contain(e => e.DocumentId == _document!.Id && e.DaysLeft == days);

    [Then("el paquete contiene el documento y una firma {string}")]
    public async Task ThenPackage(string algorithm)
    {
        var package = await _response!.Content.ReadFromJsonAsync<OfflinePackageDto>();
        package!.Documents.Should().Contain(d => d.Id == _document!.Id);
        package.Signature.Should().NotBeNullOrWhiteSpace();
        package.Algorithm.Should().Be(algorithm);
    }
}
