using System.Net;
using System.Net.Http.Json;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Users;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Users;

[Collection(nameof(ApiCollection))]
public class UpdateUserTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> UpdateAsync(HttpClient client, Guid id, UpdateUserRequest request)
        => client.PutAsJsonAsync($"/api/users/{id}", request, HttpContentExtensions.JsonOptions);

    [Fact]
    public async Task Administrador_altera_o_nome_e_o_papel()
    {
        var member = await factory.CreateUserAsync();
        var building = await factory.CreateBuildingAsync();

        var response = await UpdateAsync(await factory.CreateClientAsync(UserRole.Admin), member.Id, new UpdateUserRequest("  Ana Souza  ", UserRole.Manager, building.Id));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadJsonAsync<UserResponse>();
        Assert.Equal(("Ana Souza", UserRole.Manager, (Guid?)building.Id), (user.FullName, user.Role, user.BuildingId));
        Assert.NotNull(user.UpdatedAt);
    }

    [Fact]
    public async Task Gestor_que_deixa_de_ser_gestor_perde_o_edificio()
    {
        var manager = await factory.CreateUserAsync(UserRole.Manager);

        var response = await UpdateAsync(await factory.CreateClientAsync(UserRole.Admin), manager.Id, new UpdateUserRequest(manager.FullName, UserRole.Member));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadJsonAsync<UserResponse>();
        Assert.Equal((UserRole.Member, (Guid?)null), (user.Role, user.BuildingId));
    }

    [Fact]
    public async Task Administrador_nao_rebaixa_o_proprio_papel_mas_altera_o_proprio_nome()
    {
        var admin = await factory.CreateUserAsync(UserRole.Admin);
        var client = factory.CreateClientFor(admin);

        var demote = await UpdateAsync(client, admin.Id, new UpdateUserRequest(admin.FullName, UserRole.Member));
        var rename = await UpdateAsync(client, admin.Id, new UpdateUserRequest("Administração da Biblioteca", UserRole.Admin));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, demote.StatusCode);
        Assert.Equal(ErrorCodes.UserSelfProtection, (await demote.Content.ReadJsonAsync<ErrorResponse>()).Code);
        Assert.Equal(HttpStatusCode.OK, rename.StatusCode);
    }

    [Fact]
    public async Task Usuario_inexistente_nao_e_encontrado()
    {
        var response = await UpdateAsync(await factory.CreateClientAsync(UserRole.Admin), Guid.NewGuid(), new UpdateUserRequest("Ana Souza", UserRole.Member));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Nome_curto_demais_e_recusado()
    {
        var member = await factory.CreateUserAsync();

        var response = await UpdateAsync(await factory.CreateClientAsync(UserRole.Admin), member.Id, new UpdateUserRequest("Al", UserRole.Member));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await response.Content.ReadJsonAsync<ErrorResponse>()).Errors!.ContainsKey("fullName"));
    }
}
