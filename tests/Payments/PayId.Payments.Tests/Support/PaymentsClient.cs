using System.Net.Http.Json;
using PayId.Payments.Application;

namespace PayId.Payments.Tests.Support;

/// <summary>Atajos HTTP para preparar escenarios.</summary>
public static class PaymentsClient
{
    public static async Task<HttpResponseMessage> PostWithKeyAsync(this HttpClient client, string url, object body, string? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key ?? Guid.NewGuid().ToString());
        return await client.SendAsync(request);
    }

    public static async Task<TransportCardDto> LinkCardAsync(this HttpClient client, string cardNumber = "1234567890123456")
    {
        var response = await client.PostAsJsonAsync("/api/v1/wallet/cards", new { cardNumber, @operator = "Metropolitano", alias = "Trabajo" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TransportCardDto>())!;
    }

    public static async Task RechargeWalletAsync(this HttpClient client, decimal amount)
    {
        var response = await client.PostWithKeyAsync("/api/v1/wallet/recharge", new { amount, paymentToken = "tok_visa_4242" });
        response.EnsureSuccessStatusCode();
    }

    public static async Task<decimal> BalanceAsync(this HttpClient client) =>
        (await client.GetFromJsonAsync<WalletBalanceDto>("/api/v1/wallet/balance"))!.Balance;
}
