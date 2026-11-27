using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using PayId.Identity.Application;
using PayId.Identity.Tests.Support;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Identity.Tests.Integration;

/// <summary>Pruebas de integración HTTP + MySQL real (Testcontainers).</summary>
public class AuthEndpointsTests
{
    [Fact]
    public async Task Register_then_login_returns_tokens_and_publishes_UserRegistered()
    {
        var api = await IdentityApi.GetAsync();
        var client = api.CreateClient();
        var email = IdentityApi.UniqueEmail();

        var user = await IdentityApi.RegisterAsync(client, email);
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = email, password = "Segura2025" });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var tokens = await login.Content.ReadFromJsonAsync<AuthTokensDto>();
        tokens!.AccessToken.Should().NotBeNullOrEmpty();
        tokens.UserId.Should().Be(user.Id);
        (await api.PublishedAsync<UserRegistered>()).Should().Contain(e => e.UserId == user.Id);
    }

    [Fact]
    public async Task Duplicate_email_returns_409()
    {
        var api = await IdentityApi.GetAsync();
        var client = api.CreateClient();
        var email = IdentityApi.UniqueEmail();
        await IdentityApi.RegisterAsync(client, email);

        var again = await client.PostAsJsonAsync("/api/v1/users", new { email, fullName = "Otro", password = "Segura2025" });

        again.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_logout_revokes_it()
    {
        var api = await IdentityApi.GetAsync();
        var client = api.CreateClient();
        var email = IdentityApi.UniqueEmail();
        await IdentityApi.RegisterAsync(client, email);
        var tokens = await (await client.PostAsJsonAsync("/api/v1/auth/login", new { identifier = email, password = "Segura2025" }))
            .Content.ReadFromJsonAsync<AuthTokensDto>();

        var refreshed = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens!.RefreshToken });
        refreshed.StatusCode.Should().Be(HttpStatusCode.OK);
        var newTokens = await refreshed.Content.ReadFromJsonAsync<AuthTokensDto>();
        (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = tokens.RefreshToken }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized, "el refresh token anterior fue rotado");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newTokens!.AccessToken);
        (await client.PostAsJsonAsync("/api/v1/auth/logout", new { refreshToken = newTokens.RefreshToken }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = newTokens.RefreshToken }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Validation_endpoints_require_a_token()
    {
        var api = await IdentityApi.GetAsync();
        var response = await api.CreateClient().PostAsJsonAsync("/api/v1/identity/validations", new { dni = "45678912" });
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Swagger_document_lists_all_identity_endpoints()
    {
        var api = await IdentityApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("/api/v1/users").And.Contain("/api/v1/auth/login").And.Contain("/api/v1/auth/refresh")
            .And.Contain("/api/v1/auth/logout").And.Contain("/api/v1/identity/validations");
    }
}
