using System.Net.Http.Json;
using PayId.Compliance.Application;
using PayId.Compliance.Tests.Support;
using PayId.Shared.Messaging.Contracts;

namespace PayId.Compliance.Tests.Integration;

public class ConsentEndpointsTests
{
    [Fact]
    public async Task New_user_sees_every_consent_type_not_granted()
    {
        var api = await ComplianceApi.GetAsync();
        var consents = await api.CreateClientFor(Guid.NewGuid()).GetFromJsonAsync<List<ConsentDto>>("/api/v1/compliance/consents");
        consents.Should().HaveCount(4).And.OnlyContain(c => !c.Granted);
    }

    [Fact]
    public async Task Granting_a_consent_publishes_ConsentUpdated_and_keeps_history()
    {
        var api = await ComplianceApi.GetAsync();
        var userId = Guid.NewGuid();
        var client = api.CreateClientFor(userId);

        await client.PutAsJsonAsync("/api/v1/compliance/consents/Marketing", new { granted = true, version = "2026-01" });
        await client.PutAsJsonAsync("/api/v1/compliance/consents/Marketing", new { granted = false, version = "2026-01" });

        (await client.GetFromJsonAsync<List<ConsentRecordDto>>("/api/v1/compliance/consents/history")).Should().HaveCount(2);
        (await api.PublishedAsync<ConsentUpdated>()).Should().Contain(e => e.UserId == userId && e.ConsentType == "Marketing" && !e.Granted);
    }

    [Fact]
    public async Task Swagger_document_lists_all_compliance_endpoints()
    {
        var api = await ComplianceApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("\"/api/v1/compliance/consents\"").And.Contain("/api/v1/compliance/consents/{type}").And.Contain("/api/v1/compliance/consents/history");
    }
}
