using System.Net;
using System.Net.Http.Json;
using PayId.Notifications.Application;
using PayId.Notifications.Tests.Support;
using PayId.Shared.Application;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Notifications.Tests.Integration;

public class NotificationEndpointsTests
{
    [Fact]
    public async Task Redelivered_event_creates_a_single_notification()
    {
        var api = await NotificationsApi.GetAsync();
        var userId = Guid.NewGuid();
        var @event = new PaymentCompleted(Guid.NewGuid(), userId, "WalletRecharge", 50m, "PG-1");

        await api.DeliverAsync(@event);
        await api.DeliverAsync(@event);

        var page = await api.CreateClientFor(userId).GetFromJsonAsync<PagedResult<NotificationDto>>("/api/v1/notifications");
        page!.Total.Should().Be(1);
    }

    [Fact]
    public async Task Another_user_cannot_mark_my_notification()
    {
        var api = await NotificationsApi.GetAsync();
        var userId = Guid.NewGuid();
        await api.DeliverAsync(new AccountLocked(userId, DateTime.UtcNow.AddMinutes(15)));
        var mine = (await api.CreateClientFor(userId).GetFromJsonAsync<PagedResult<NotificationDto>>("/api/v1/notifications"))!.Items[0];

        var response = await api.CreateClientFor(Guid.NewGuid()).PatchAsync($"/api/v1/notifications/{mine.Id}/read", null);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Swagger_document_lists_all_notification_endpoints()
    {
        var api = await NotificationsApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("\"/api/v1/notifications\"").And.Contain("/api/v1/notifications/{id}/read").And.Contain("/api/v1/notifications/unread-count");
    }
}
