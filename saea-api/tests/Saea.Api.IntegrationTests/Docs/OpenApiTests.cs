using System.Net.Http.Json;
using System.Text.Json;
using Saea.Api.IntegrationTests.Infrastructure;

namespace Saea.Api.IntegrationTests.Docs;

[Collection(nameof(ApiCollection))]
public class OpenApiTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Documento_openapi_declara_a_autenticacao_bearer()
    {
        var document = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        Assert.Equal("SAEA API", document.GetProperty("info").GetProperty("title").GetString());
        var bearer = document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
    }
}
