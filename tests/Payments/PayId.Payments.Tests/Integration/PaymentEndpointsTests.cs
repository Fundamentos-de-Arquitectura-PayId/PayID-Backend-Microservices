using System.Net;
using System.Net.Http.Json;
using PayId.Payments.Application;
using PayId.Payments.Tests.Support;
using PayId.Shared.Application;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Payments.Tests.Integration;

public class PaymentEndpointsTests
{
    [Fact]
    public async Task Top_up_with_same_idempotency_key_charges_once()
    {
        var api = await PaymentsApi.GetAsync();
        var client = api.CreateClientFor(Guid.NewGuid());
        var card = await client.LinkCardAsync();
        await client.RechargeWalletAsync(100m);

        var first = await client.PostWithKeyAsync("/api/v1/payments/top-ups", new { cardId = card.Id, amount = 20m, method = "Wallet" }, "same-key");
        var second = await client.PostWithKeyAsync("/api/v1/payments/top-ups", new { cardId = card.Id, amount = 20m, method = "Wallet" }, "same-key");

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        (await first.Content.ReadFromJsonAsync<PaymentDto>())!.Id.Should().Be((await second.Content.ReadFromJsonAsync<PaymentDto>())!.Id);
        (await client.BalanceAsync()).Should().Be(80m);
        (await api.PublishedAsync<PaymentCompleted>()).Should().Contain(e => e.Type == "TransportTopUp");
    }

    [Fact]
    public async Task Missing_idempotency_key_returns_400()
    {
        var api = await PaymentsApi.GetAsync();
        var client = api.CreateClientFor(Guid.NewGuid());
        var response = await client.PostAsJsonAsync("/api/v1/wallet/recharge", new { amount = 50m, paymentToken = "tok_visa" });
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Transactions_are_paged_most_recent_first()
    {
        var api = await PaymentsApi.GetAsync();
        var client = api.CreateClientFor(Guid.NewGuid());
        await client.RechargeWalletAsync(50m);
        await client.RechargeWalletAsync(60m);
        await client.RechargeWalletAsync(70m);

        var page = await client.GetFromJsonAsync<PagedResult<TransactionDto>>("/api/v1/transactions?page=1&size=2");

        page!.Total.Should().Be(3);
        page.Items.Should().HaveCount(2);
        page.Items[0].BalanceAfter.Should().Be(180m);
    }

    [Fact]
    public async Task Swagger_document_lists_all_payment_endpoints()
    {
        var api = await PaymentsApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        foreach (var path in new[] { "/api/v1/wallet/cards", "/api/v1/wallet/balance", "/api/v1/wallet/recharge", "/api/v1/wallet/transfer",
                     "/api/v1/wallet/transactions", "/api/v1/payments/top-ups", "/api/v1/payments/debts", "/api/v1/payments/debts/{id}/pay",
                     "/api/v1/payments/{id}", "/api/v1/transactions" })
            json.Should().Contain($"\"{path}\"");
    }
}
