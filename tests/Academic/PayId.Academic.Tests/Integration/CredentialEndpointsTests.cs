using System.Net;
using System.Net.Http.Json;
using PayId.Academic.Tests.Support;

namespace PayId.Academic.Tests.Integration;

public class CredentialEndpointsTests
{
    [Fact]
    public async Task Duplicate_diploma_returns_409()
    {
        var api = await AcademicApi.GetAsync();
        var client = api.CreateClientFor(Guid.NewGuid());
        var body = new { university = "UPC", degreeName = "Bachiller", degreeType = "Bachelor", diplomaCode = "DUP-001" };
        (await client.PostAsJsonAsync("/api/v1/academic/credentials", body)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.PostAsJsonAsync("/api/v1/academic/credentials", body)).StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Swagger_document_lists_all_academic_endpoints()
    {
        var api = await AcademicApi.GetAsync();
        var json = await api.CreateClient().GetStringAsync("/swagger/v1/swagger.json");
        json.Should().Contain("\"/api/v1/academic/credentials\"").And.Contain("/api/v1/academic/credentials/{id}");
    }
}
