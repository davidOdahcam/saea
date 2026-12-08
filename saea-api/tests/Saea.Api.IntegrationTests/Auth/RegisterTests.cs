using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Auth;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Auth;

[Collection(nameof(ApiCollection))]
public class RegisterTests(SaeaApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail() => $"{Guid.NewGuid():N}@saea.ufrrj.br";

    [Fact]
    public async Task Cadastro_cria_membro_e_permite_login()
    {
        var email = NewEmail();

        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Carla Souza", email, "Senha@123"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var session = await response.Content.ReadJsonAsync<LoginResponse>();
        Assert.Equal(UserRole.Member, session.User.Role);
        Assert.False(string.IsNullOrWhiteSpace(session.Token));

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Senha@123"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Email_ja_cadastrado_responde_409()
    {
        var user = await factory.CreateUserAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Outra Pessoa", user.Email, "Senha@123"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("user.email_in_use", (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Senha_curta_responde_400_no_campo_password()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Carla Souza", NewEmail(), "123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("password", (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Errors!.Keys);
    }
}
