using System.Net;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Users;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Users;

[Collection(nameof(ApiCollection))]
public class ListUsersTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Administrador_busca_pelo_email_e_filtra_por_papel_e_situacao()
    {
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        var inactive = await factory.CreateUserAsync(UserRole.Manager, active: false);
        var client = await factory.CreateClientAsync(UserRole.Admin);

        var byEmail = await (await client.GetAsync($"/api/users?q={manager.Email}")).Content.ReadJsonAsync<PagedResponse<UserResponse>>();
        var inactiveManagers = await (await client.GetAsync("/api/users?role=Manager&active=false&pageSize=100")).Content.ReadJsonAsync<PagedResponse<UserResponse>>();

        var found = Assert.Single(byEmail.Items);
        Assert.Equal((manager.Id, manager.FullName, UserRole.Manager, manager.BuildingId, true), (found.Id, found.FullName, found.Role, found.BuildingId, found.IsActive));
        Assert.Equal(1, byEmail.Total);
        Assert.Contains(inactiveManagers.Items, u => u.Id == inactive.Id);
        Assert.All(inactiveManagers.Items, u => Assert.Equal((UserRole.Manager, false), (u.Role, u.IsActive)));
    }

    [Fact]
    public async Task Pagina_os_resultados()
    {
        for (var i = 0; i < 3; i++)
            await factory.CreateUserAsync();
        var client = await factory.CreateClientAsync(UserRole.Admin);

        var page = await (await client.GetAsync("/api/users?page=2&pageSize=2")).Content.ReadJsonAsync<PagedResponse<UserResponse>>();

        Assert.Equal((2, 2), (page.Page, page.PageSize));
        Assert.Equal(2, page.Items.Count);
        Assert.True(page.Total >= 4);
    }

    [Fact]
    public async Task Parametros_de_pagina_invalidos_sao_recusados()
    {
        var response = await (await factory.CreateClientAsync(UserRole.Admin)).GetAsync("/api/users?page=0&pageSize=500");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadJsonAsync<ErrorResponse>();
        Assert.True(error.Errors!.ContainsKey("page"));
        Assert.True(error.Errors!.ContainsKey("pageSize"));
    }

    [Fact]
    public async Task Busca_um_usuario_pelo_id()
    {
        var member = await factory.CreateUserAsync();
        var client = await factory.CreateClientAsync(UserRole.Admin);

        var user = await (await client.GetAsync($"/api/users/{member.Id}")).Content.ReadJsonAsync<UserResponse>();
        var missing = await client.GetAsync($"/api/users/{Guid.NewGuid()}");

        Assert.Equal((member.Email, UserRole.Member), (user.Email, user.Role));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(ErrorCodes.UserNotFound, (await missing.Content.ReadJsonAsync<ErrorResponse>()).Code);
    }

    [Theory]
    [InlineData(UserRole.Member)]
    [InlineData(UserRole.Manager)]
    public async Task So_o_administrador_gerencia_usuarios(UserRole role)
    {
        var response = await (await factory.CreateClientAsync(role)).GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
