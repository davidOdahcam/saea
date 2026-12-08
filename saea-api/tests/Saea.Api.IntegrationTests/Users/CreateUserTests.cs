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
public class CreateUserTests(SaeaApiFactory factory)
{
    private static Task<HttpResponseMessage> CreateAsync(HttpClient client, CreateUserRequest request)
        => client.PostAsJsonAsync("/api/users", request, HttpContentExtensions.JsonOptions);

    private static string NewEmail() => $"{Guid.NewGuid():N}@saea.ufrrj.br";

    [Fact]
    public async Task Administrador_cria_um_gestor_que_ja_consegue_entrar()
    {
        var building = await factory.CreateBuildingAsync();
        var email = NewEmail();

        var response = await CreateAsync(await factory.CreateClientAsync(UserRole.Admin),
            new CreateUserRequest("  Carla Dias  ", $"  {email.ToUpperInvariant()} ", "Senha@123", UserRole.Manager, building.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var user = await response.Content.ReadJsonAsync<UserResponse>();
        Assert.Equal(("Carla Dias", email, UserRole.Manager, (Guid?)building.Id, true), (user.FullName, user.Email, user.Role, user.BuildingId, user.IsActive));

        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Senha@123"));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(UserRole.Manager, (await login.Content.ReadJsonAsync<LoginResponse>()).User.Role);
    }

    [Fact]
    public async Task Edificio_e_obrigatorio_para_o_gestor_e_exclusivo_dele()
    {
        var building = await factory.CreateBuildingAsync();
        var client = await factory.CreateClientAsync(UserRole.Admin);

        var managerWithout = await CreateAsync(client, new CreateUserRequest("Carla Dias", NewEmail(), "Senha@123", UserRole.Manager));
        var memberWith = await CreateAsync(client, new CreateUserRequest("Bruno Lima", NewEmail(), "Senha@123", UserRole.Member, building.Id));

        Assert.Equal(HttpStatusCode.BadRequest, managerWithout.StatusCode);
        Assert.Equal(["Escolha o edifício em que o gestor vai atuar."], (await managerWithout.Content.ReadJsonAsync<ErrorResponse>()).Errors!["buildingId"]);
        Assert.Equal(HttpStatusCode.BadRequest, memberWith.StatusCode);
        Assert.Equal(["Só o gestor é vinculado a um edifício."], (await memberWith.Content.ReadJsonAsync<ErrorResponse>()).Errors!["buildingId"]);
    }

    [Fact]
    public async Task Edificio_inexistente_nao_e_encontrado()
    {
        var response = await CreateAsync(await factory.CreateClientAsync(UserRole.Admin), new CreateUserRequest("Carla Dias", NewEmail(), "Senha@123", UserRole.Manager, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ErrorCodes.BuildingNotFound, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Email_ja_usado_resulta_em_conflito()
    {
        var existing = await factory.CreateUserAsync();

        var response = await CreateAsync(await factory.CreateClientAsync(UserRole.Admin), new CreateUserRequest("Outra Pessoa", existing.Email, "Senha@123", UserRole.Member));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(ErrorCodes.EmailInUse, (await response.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Fact]
    public async Task Dados_invalidos_sao_recusados_com_os_campos_indicados()
    {
        var response = await CreateAsync(await factory.CreateClientAsync(UserRole.Admin), new CreateUserRequest("Al", "sem-arroba", "curta", (UserRole)9));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.True(error.Errors!.ContainsKey("fullName"));
        Assert.True(error.Errors.ContainsKey("email"));
        Assert.True(error.Errors.ContainsKey("password"));
        Assert.True(error.Errors.ContainsKey("role"));
    }

    [Fact]
    public async Task Gestor_nao_cria_usuarios()
    {
        var response = await CreateAsync(await factory.CreateClientAsync(UserRole.Manager), new CreateUserRequest("Carla Dias", NewEmail(), "Senha@123", UserRole.Admin));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
