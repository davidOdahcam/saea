using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Auth;
using Saea.Application.Users;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Users;

[Collection(nameof(ApiCollection))]
public class UserAccessTests(SaeaApiFactory factory)
{
    private Task<HttpResponseMessage> LoginAsync(string email)
        => factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, TestData.DefaultPassword));

    [Fact]
    public async Task Usuario_inativado_nao_entra_e_volta_a_entrar_quando_reativado()
    {
        var member = await factory.CreateUserAsync();
        var admin = await factory.CreateClientAsync(UserRole.Admin);

        var deactivated = await (await admin.PatchAsync($"/api/users/{member.Id}/deactivate", null)).Content.ReadJsonAsync<UserResponse>();
        var blocked = await LoginAsync(member.Email);
        var activated = await (await admin.PatchAsync($"/api/users/{member.Id}/activate", null)).Content.ReadJsonAsync<UserResponse>();
        var allowed = await LoginAsync(member.Email);

        Assert.False(deactivated.IsActive);
        Assert.Equal(HttpStatusCode.Unauthorized, blocked.StatusCode);
        Assert.Equal(ErrorCodes.InactiveAccount, (await blocked.Content.ReadJsonAsync<ErrorResponse>()).Code);
        Assert.True(activated.IsActive);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task Administrador_nao_inativa_a_propria_conta()
    {
        var admin = await factory.CreateUserAsync(UserRole.Admin);

        var response = await factory.CreateClientFor(admin).PatchAsync($"/api/users/{admin.Id}/deactivate", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(ErrorCodes.UserSelfProtection, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Ativar_ou_inativar_de_novo_nao_muda_nada()
    {
        var member = await factory.CreateUserAsync();
        var admin = await factory.CreateClientAsync(UserRole.Admin);

        var activated = await admin.PatchAsync($"/api/users/{member.Id}/activate", null);

        Assert.Equal(HttpStatusCode.OK, activated.StatusCode);
        Assert.True((await activated.Content.ReadJsonAsync<UserResponse>()).IsActive);
    }

    [Fact]
    public async Task Usuario_inexistente_nao_e_encontrado()
    {
        var response = await (await factory.CreateClientAsync(UserRole.Admin)).PatchAsync($"/api/users/{Guid.NewGuid()}/deactivate", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
