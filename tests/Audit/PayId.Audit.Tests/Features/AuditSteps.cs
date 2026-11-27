using System.Net.Http.Json;
using PayId.Audit.Application;
using PayId.Audit.Tests.Support;
using PayId.Shared.Application;
using PayId.Shared.Messaging.Contracts;
using Reqnroll;

namespace PayId.Audit.Tests.Features;

[Binding]
public sealed class AuditSteps
{
    private AuditApiFactory _api = null!;
    private Guid _userId;

    [BeforeScenario]
    public async Task StartAsync() => _api = await AuditApi.GetAsync();

    private Task<PagedResult<AuditEntryDto>?> MyEventsAsync(string type) =>
        _api.CreateClientFor(_userId).GetFromJsonAsync<PagedResult<AuditEntryDto>>($"/api/v1/audit/events?eventType={type}");

    [Given("que soy un usuario de PayID")]
    public void GivenUser() => _userId = Guid.NewGuid();

    [When("Pagos publica PaymentCompleted para mi cuenta")]
    public Task WhenPayment() => _api.DeliverAsync(new PaymentCompleted(Guid.NewGuid(), _userId, "TransportTopUp", 20m, "OP-1"));

    [When("el mismo evento AccountLocked llega {int} veces")]
    public async Task WhenRepeated(int times)
    {
        var @event = new AccountLocked(_userId, DateTime.UtcNow.AddMinutes(15));
        for (var i = 0; i < times; i++) await _api.DeliverAsync(@event);
    }

    [Then("mi registro de auditoría contiene el evento {string}")]
    public async Task ThenContains(string type) => (await MyEventsAsync(type))!.Items.Should().Contain(e => e.EventType == type);

    [Then("mi registro de auditoría tiene {int} evento {string}")]
    public async Task ThenCount(int count, string type) => (await MyEventsAsync(type))!.Total.Should().Be(count);
}
