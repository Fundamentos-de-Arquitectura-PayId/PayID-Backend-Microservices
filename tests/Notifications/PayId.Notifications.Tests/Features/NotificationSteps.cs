using System.Globalization;
using System.Net.Http.Json;
using PayId.Notifications.Application;
using PayId.Notifications.Tests.Support;
using PayId.Shared.Application;
using PayId.Shared.Messaging.Contracts;
using Reqnroll;

namespace PayId.Notifications.Tests.Features;

[Binding]
public sealed class NotificationSteps
{
    private NotificationsApiFactory _api = null!;
    private HttpClient _client = null!;
    private Guid _userId;
    private HttpResponseMessage? _response;
    private PagedResult<NotificationDto>? _page;

    [BeforeScenario]
    public async Task StartAsync() => _api = await NotificationsApi.GetAsync();

    private async Task<NotificationDto> LatestAsync() =>
        (await _client.GetFromJsonAsync<PagedResult<NotificationDto>>("/api/v1/notifications?page=1&size=1"))!.Items[0];

    [Given("que soy un usuario con el centro de notificaciones vacío")]
    public void GivenUser()
    {
        _userId = Guid.NewGuid();
        _client = _api.CreateClientFor(_userId);
    }

    [Given("Documentos publica que mi pasaporte vence en {int} días")]
    [When("Documentos publica que mi pasaporte vence en {int} días")]
    public Task DocumentExpiring(int days) =>
        _api.DeliverAsync(new DocumentExpiring(Guid.NewGuid(), _userId, "Passport", DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days), days));

    [When("Documentos publica que mi renovación cambió a {string}")]
    public Task RenewalChanged(string status) => _api.DeliverAsync(new RenewalStatusChanged(Guid.NewGuid(), Guid.NewGuid(), _userId, status));

    [Given(@"^Pagos publica que completé un pago de S/ (\d+\.\d{2})$")]
    public Task PaymentCompleted(string amount) =>
        _api.DeliverAsync(new PaymentCompleted(Guid.NewGuid(), _userId, "TransportTopUp", decimal.Parse(amount, CultureInfo.InvariantCulture), "OP-TEST"));

    [When("marco la notificación más reciente como leída")]
    public async Task WhenMarkRead() => _response = await _client.PatchAsync($"/api/v1/notifications/{(await LatestAsync()).Id}/read", null);

    [When("consulto mis notificaciones con tamaño de página {int}")]
    public async Task WhenPage(int size) => _page = await _client.GetFromJsonAsync<PagedResult<NotificationDto>>($"/api/v1/notifications?page=1&size={size}");

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("tengo {int} notificación no leída")]
    [Then("tengo {int} notificaciones no leídas")]
    public async Task ThenUnread(int count) =>
        (await _client.GetFromJsonAsync<UnreadCountDto>("/api/v1/notifications/unread-count"))!.Unread.Should().Be(count);

    [Then("la notificación más reciente tiene el título {string}")]
    public async Task ThenTitle(string title) => (await LatestAsync()).Title.Should().Be(title);

    [Then("el mensaje de la notificación más reciente contiene {string}")]
    public async Task ThenMessage(string text) => (await LatestAsync()).Message.Should().Contain(text);

    [Then("la página tiene {int} notificaciones de un total de {int}")]
    public void ThenPage(int items, int total)
    {
        _page!.Items.Should().HaveCount(items);
        _page.Total.Should().Be(total);
    }
}
