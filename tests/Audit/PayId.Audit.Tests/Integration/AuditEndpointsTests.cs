using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using PayId.Audit.Application;
using PayId.Audit.Tests.Support;
using PayId.Shared.Application;
using PayId.Shared.Messaging;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Audit.Tests.Integration;

public class AuditEndpointsTests
{
    [Fact]
    public async Task Service_subscribes_to_every_event_contract()
    {
        var api = await AuditApi.GetAsync();
        var subscriptions = api.Services.GetRequiredService<EventSubscriptions>();
        var contracts = typeof(IntegrationEvent).Assembly.GetTypes()
            .Count(t => !t.IsAbstract && t.IsSubclassOf(typeof(IntegrationEvent)) && t.Namespace == "PayId.Shared.Messaging.Contracts");
        subscriptions.Topics.Should().HaveCount(contracts).And.ContainKey("payid.payment-completed").And.ContainKey("payid.document-registered");
    }

    [Fact]
    public async Task Regular_user_cannot_query_other_users_events()
    {
        var api = await AuditApi.GetAsync();
        var response = await api.CreateClientFor(Guid.NewGuid()).GetAsync($"/api/v1/audit/events?userId={Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Auditor_can_filter_by_user_and_event_type()
    {
        var api = await AuditApi.GetAsync();
        var userId = Guid.NewGuid();
        await api.DeliverAsync(new UserRegistered(userId, "a@payid.test", null, "Ana"));
        await api.DeliverAsync(new LoginFailed(userId, 1));

        var page = await api.CreateClientFor(Guid.NewGuid(), "auditor")
            .GetFromJsonAsync<PagedResult<AuditEntryDto>>($"/api/v1/audit/events?userId={userId}&eventType=LoginFailed");

        page!.Total.Should().Be(1);
        page.Items[0].Topic.Should().Be("payid.login-failed");
    }

    [Fact]
    public async Task Swagger_document_lists_the_audit_endpoint()
    {
        var api = await AuditApi.GetAsync();
        (await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json")).Should().Contain("\"/api/v1/audit/events\"");
    }
}
