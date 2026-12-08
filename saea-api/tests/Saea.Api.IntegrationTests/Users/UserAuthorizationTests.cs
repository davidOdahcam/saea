using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Enums;

namespace Saea.Api.IntegrationTests.Users;

[Collection(nameof(ApiCollection))]
public class UserAuthorizationTests(SaeaApiFactory factory)
{
    public static TheoryData<string, string> Endpoints => new()
    {
        { "GET", "/api/users" },
        { "GET", "/api/users/{id}" },
        { "POST", "/api/users" },
        { "PUT", "/api/users/{id}" },
        { "PATCH", "/api/users/{id}/activate" },
        { "PATCH", "/api/users/{id}/deactivate" },
        { "PATCH", "/api/users/{id}/password" }
    };

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url.Replace("{id}", Guid.NewGuid().ToString()));
        if (method != "GET")
            request.Content = JsonContent.Create(new { fullName = "Pessoa de Teste", email = "x@saea.ufrrj.br", password = "Senha@123", role = "Member" });
        return client.SendAsync(request);
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Membro_e_gestor_nao_gerenciam_usuarios(string method, string url)
    {
        foreach (var role in new[] { UserRole.Member, UserRole.Manager })
        {
            var response = await SendAsync(await factory.CreateClientAsync(role), method, url);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
    }

    [Theory]
    [MemberData(nameof(Endpoints))]
    public async Task Gestao_de_usuarios_exige_sessao(string method, string url)
    {
        var response = await SendAsync(factory.CreateClient(), method, url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
