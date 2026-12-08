using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Auth;
using Saea.Application.Users;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Users;

[Collection(nameof(ApiCollection))]
public class ResetPasswordTests(SaeaApiFactory factory)
{
    private Task<HttpResponseMessage> LoginAsync(string email, string password)
        => factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));

    [Fact]
    public async Task Nova_senha_passa_a_valer_e_a_antiga_deixa_de_valer()
    {
        var member = await factory.CreateUserAsync();
        var admin = await factory.CreateClientAsync(UserRole.Admin);

        var response = await admin.PatchAsJsonAsync($"/api/users/{member.Id}/password", new ResetPasswordRequest("NovaSenha@2026"), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(member.Email, "NovaSenha@2026")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(member.Email, TestData.DefaultPassword)).StatusCode);
    }

    [Fact]
    public async Task Senha_com_menos_de_8_caracteres_e_recusada()
    {
        var member = await factory.CreateUserAsync();

        var response = await (await factory.CreateClientAsync(UserRole.Admin)).PatchAsJsonAsync($"/api/users/{member.Id}/password", new ResetPasswordRequest("curta"), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Content.ReadJsonAsync<ErrorResponse>()).Errors!.ContainsKey("password"));
    }

    [Fact]
    public async Task Gestor_nao_redefine_senhas()
    {
        var member = await factory.CreateUserAsync();

        var response = await (await factory.CreateClientAsync(UserRole.Manager)).PatchAsJsonAsync($"/api/users/{member.Id}/password", new ResetPasswordRequest("NovaSenha@2026"), HttpContentExtensions.JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
