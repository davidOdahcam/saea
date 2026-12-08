using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;

namespace Saea.Api.IntegrationTests.Health;

[Collection(nameof(ApiCollection))]
public class HealthCheckTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Health_responde_healthy_com_o_banco_disponivel()
    {
        var response = await factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
