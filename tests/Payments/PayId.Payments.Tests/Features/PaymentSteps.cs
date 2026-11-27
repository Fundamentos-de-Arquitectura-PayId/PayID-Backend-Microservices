using System.Globalization;
using System.Net.Http.Json;
using PayId.Payments.Application;
using PayId.Payments.Tests.Support;
using PayId.Shared.Application;
using PayId.Shared.Messaging.Contracts;
using Reqnroll;

namespace PayId.Payments.Tests.Features;

[Binding]
public sealed class PaymentSteps
{
    private PaymentsApiFactory _api = null!;
    private HttpClient _client = null!;
    private TransportCardDto? _card;
    private TransportCardDto? _otherCard;
    private Guid _recipientId;
    private HttpResponseMessage? _response;
    private PaymentDto? _payment;
    private List<DebtDto> _debts = [];
    private PagedResult<TransactionDto>? _history;

    private static decimal Money(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    [BeforeScenario]
    public async Task StartAsync() => _api = await PaymentsApi.GetAsync();

    [Given("que soy un usuario de la billetera")]
    public void GivenUser() => _client = _api.CreateClientFor(Guid.NewGuid());

    [Given("que soy un usuario con la tarjeta de transporte {string} vinculada")]
    public async Task GivenUserWithCard(string number)
    {
        GivenUser();
        _card = await _client.LinkCardAsync(number);
    }

    [Given("que también tengo vinculada la tarjeta {string}")]
    public async Task GivenOtherCard(string number) => _otherCard = await _client.LinkCardAsync(number);

    [Given(@"^mi billetera tiene S/ (-?\d+\.\d{2})$")]
    public Task GivenWallet(string amount) => _client.RechargeWalletAsync(Money(amount));

    private async Task TopUp(TransportCardDto card, string amount, string method, string? token, string? key)
    {
        _response = await _client.PostWithKeyAsync("/api/v1/payments/top-ups", new { cardId = card.Id, amount = Money(amount), method, paymentToken = token }, key);
        if (_response.IsSuccessStatusCode) _payment = await _response.Content.ReadFromJsonAsync<PaymentDto>();
    }

    [When(@"^recargo S/ (-?\d+\.\d{2}) a mi tarjeta pagando con ""([^""]*)""$")]
    public Task WhenTopUp(string amount, string method) => TopUp(_card!, amount, method, null, null);

    [When(@"^recargo S/ (-?\d+\.\d{2}) a mi tarjeta pagando con ""([^""]*)"" con la clave ""([^""]*)""$")]
    public Task WhenTopUpWithKey(string amount, string method, string key) => TopUp(_card!, amount, method, null, key + _card!.Id);

    [When(@"^recargo S/ (-?\d+\.\d{2}) a mi tarjeta pagando con ""([^""]*)"" y el token ""([^""]*)""$")]
    public Task WhenTopUpWithToken(string amount, string method, string token) => TopUp(_card!, amount, method, token, null);

    [When(@"^recargo S/ (-?\d+\.\d{2}) a esa tarjeta pagando con ""([^""]*)""$")]
    public Task WhenTopUpOther(string amount, string method) => TopUp(_otherCard!, amount, method, null, null);

    [When(@"^recargo mi billetera con S/ (-?\d+\.\d{2})$")]
    public async Task WhenRechargeWallet(string amount)
    {
        _response = await _client.PostWithKeyAsync("/api/v1/wallet/recharge", new { amount = Money(amount), paymentToken = "tok_visa_4242" });
        if (_response.IsSuccessStatusCode) _payment = await _response.Content.ReadFromJsonAsync<PaymentDto>();
    }

    [Given(@"^transfiero S/ (-?\d+\.\d{2}) a otro usuario$")]
    [When(@"^transfiero S/ (-?\d+\.\d{2}) a otro usuario$")]
    public async Task WhenTransfer(string amount)
    {
        _recipientId = Guid.NewGuid();
        _response = await _client.PostWithKeyAsync("/api/v1/wallet/transfer", new { toUserId = _recipientId, amount = Money(amount), description = "Prueba" });
        if (_response.IsSuccessStatusCode) _payment = await _response.Content.ReadFromJsonAsync<PaymentDto>();
    }

    [Given("consulto mis deudas pendientes")]
    public async Task GivenDebts() => _debts = (await _client.GetFromJsonAsync<List<DebtDto>>("/api/v1/payments/debts"))!;

    [Given("pago la primera deuda con tarjeta")]
    [When("pago la primera deuda con tarjeta")]
    [When("pago la primera deuda con tarjeta con una nueva clave")]
    public async Task WhenPayDebt()
    {
        _response = await _client.PostWithKeyAsync($"/api/v1/payments/debts/{_debts[0].Id}/pay", new { method = "Card", paymentToken = "tok_visa_4242" });
        if (_response.IsSuccessStatusCode) _payment = await _response.Content.ReadFromJsonAsync<PaymentDto>();
    }

    [When("consulto mi historial con tamaño de página {int}")]
    public async Task WhenHistory(int size) => _history = await _client.GetFromJsonAsync<PagedResult<TransactionDto>>($"/api/v1/transactions?page=1&size={size}");

    [Then("la respuesta tiene el código {int}")]
    public void ThenStatus(int code) => ((int)_response!.StatusCode).Should().Be(code);

    [Then("el pago queda en estado {string}")]
    public void ThenPaymentStatus(string status) => _payment!.Status.Should().Be(status);

    [Then(@"^el saldo de mi billetera es S/ (-?\d+\.\d{2})$")]
    public async Task ThenWalletBalance(string amount) => (await _client.BalanceAsync()).Should().Be(Money(amount));

    [Then(@"^el saldo de mi tarjeta es S/ (-?\d+\.\d{2})$")]
    public async Task ThenCardBalance(string amount) =>
        (await _client.GetFromJsonAsync<List<TransportCardDto>>("/api/v1/wallet/cards"))!.Single(c => c.Id == _card!.Id).Balance.Should().Be(Money(amount));

    [Then(@"^el saldo del destinatario es S/ (-?\d+\.\d{2})$")]
    public async Task ThenRecipientBalance(string amount) => (await _api.CreateClientFor(_recipientId).BalanceAsync()).Should().Be(Money(amount));

    [Then("se publica el evento PaymentCompleted del pago")]
    public async Task ThenPaymentCompleted() => (await _api.PublishedAsync<PaymentCompleted>()).Should().Contain(e => e.PaymentId == _payment!.Id);

    [Then("la deuda figura como {string}")]
    public async Task ThenDebtStatus(string status) =>
        (await _client.GetFromJsonAsync<List<DebtDto>>("/api/v1/payments/debts"))!.Single(d => d.Id == _debts[0].Id).Status.Should().Be(status);

    [Then("el historial tiene {int} movimientos en total")]
    public void ThenHistoryTotal(int total) => _history!.Total.Should().Be(total);

    [Then(@"^el primer movimiento es de tipo ""([^""]*)"" por S/ (-?\d+\.\d{2})$")]
    public void ThenFirstMovement(string type, string amount)
    {
        _history!.Items[0].Type.Should().Be(type);
        _history.Items[0].Amount.Should().Be(Money(amount));
    }
}
