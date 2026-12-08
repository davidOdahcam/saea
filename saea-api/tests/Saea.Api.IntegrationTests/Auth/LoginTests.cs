using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Auth;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Auth;

[Collection(nameof(ApiCollection))]
public class LoginTests(SaeaApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Login_valido_devolve_token_aceito_pela_api()
    {
        var user = await factory.CreateUserAsync(UserRole.Manager);

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email.ToUpperInvariant(), TestData.DefaultPassword));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var login = await response.Content.ReadJsonAsync<LoginResponse>();
        Assert.Equal(user.Id, login.User.Id);
        Assert.Equal(UserRole.Manager, login.User.Role);
        Assert.True(login.ExpiresAtUtc > DateTime.UtcNow);

        var authenticated = factory.CreateClient();
        authenticated.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        Assert.Equal(HttpStatusCode.OK, (await authenticated.GetAsync("/test/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Senha_errada_responde_401_com_mensagem_generica()
    {
        var user = await factory.CreateUserAsync();

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, "SenhaErrada@1"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("auth.invalid_credentials", body!.Code);
        Assert.Equal("E-mail ou senha incorretos.", body.Detail);
    }

    [Fact]
    public async Task Conta_inativa_responde_401()
    {
        var user = await factory.CreateUserAsync(active: false);

        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email, TestData.DefaultPassword));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("auth.inactive_account", (await response.Content.ReadFromJsonAsync<ErrorResponse>())!.Code);
    }

    [Fact]
    public async Task Dados_invalidos_respondem_400()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Contains("email", body!.Errors!.Keys);
        Assert.Contains("password", body.Errors.Keys);
    }
}
