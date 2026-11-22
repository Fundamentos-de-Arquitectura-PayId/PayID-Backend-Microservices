using System.Net;
using System.Net.Http.Json;
using PayId.Documents.Application;
using PayId.Documents.Tests.Support;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Documents.Tests.Integration;

public class DocumentEndpointsTests
{
    [Fact]
    public async Task Registering_a_dni_publishes_DocumentRegistered_and_stays_pending()
    {
        var api = await DocumentsApi.GetAsync();
        var userId = Guid.NewGuid();
        var client = api.CreateClientFor(userId);

        var response = await client.PostAsJsonAsync("/api/v1/documents", new { type = "DNI", number = "45678912", expiryDate = "2030-01-01" });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var document = await response.Content.ReadFromJsonAsync<DocumentDto>();
        document!.Status.Should().Be("PendingValidation");
        (await api.PublishedAsync<DocumentRegistered>()).Should().Contain(e => e.DocumentId == document.Id && e.Type == "DNI");
    }

    [Fact]
    public async Task Another_user_cannot_read_my_document()
    {
        var api = await DocumentsApi.GetAsync();
        var mine = await (await api.CreateClientFor(Guid.NewGuid()).PostAsJsonAsync("/api/v1/documents", new { type = "Passport", number = "P998877" }))
            .Content.ReadFromJsonAsync<DocumentDto>();

        var response = await api.CreateClientFor(Guid.NewGuid()).GetAsync($"/api/v1/documents/{mine!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Deleted_document_is_no_longer_listed()
    {
        var api = await DocumentsApi.GetAsync();
        var client = api.CreateClientFor(Guid.NewGuid());
        var document = await (await client.PostAsJsonAsync("/api/v1/documents", new { type = "StudentCard", number = "U202212345" }))
            .Content.ReadFromJsonAsync<DocumentDto>();

        (await client.DeleteAsync($"/api/v1/documents/{document!.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var list = await client.GetFromJsonAsync<List<DocumentDto>>("/api/v1/documents");

        list.Should().NotContain(d => d.Id == document.Id);
    }

    [Fact]
    public async Task Swagger_document_lists_all_documents_endpoints()
    {
        var api = await DocumentsApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("/api/v1/documents").And.Contain("/api/v1/documents/{id}").And.Contain("/api/v1/documents/{id}/renewals")
            .And.Contain("/api/v1/renewals/{id}").And.Contain("/api/v1/documents/offline-package");
    }
}
