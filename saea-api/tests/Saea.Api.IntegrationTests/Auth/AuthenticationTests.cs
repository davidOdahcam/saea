using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Users.Entities;
using Saea.Infra.Services;
using Saea.IoC.Middleware;

namespace Saea.Api.IntegrationTests.Auth;

[Collection(nameof(ApiCollection))]
public class AuthenticationTests(SaeaApiFactory factory)
{
    private HttpClient ClientWithToken(string token)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private string TokenFor(User user) => factory.Services.GetRequiredService<IJwtTokenService>().Generate(user).Token;

    [Fact]
    public async Task Requisicao_sem_token_responde_401_padronizado()
    {
        var response = await factory.CreateClient().GetAsync("/test/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("auth.unauthenticated", body!.Code);
    }

    [Fact]
    public async Task Token_valido_identifica_o_usuario_e_o_papel()
    {
        var user = new User("aluna@saea.ufrrj.br", "Aluna", "hash", UserRole.Member);

        var response = await ClientWithToken(TokenFor(user)).GetAsync("/test/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(user.Id.ToString(), body.GetProperty("userId").GetString());
        Assert.Equal("Member", body.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Papel_sem_permissao_responde_403_padronizado()
    {
        var member = new User("aluna@saea.ufrrj.br", "Aluna", "hash", UserRole.Member);

        var response = await ClientWithToken(TokenFor(member)).GetAsync("/test/auth/admin");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("auth.forbidden", body!.Code);
    }

    [Fact]
    public async Task Administrador_acessa_rota_restrita()
    {
        var admin = new User("admin@saea.ufrrj.br", "Admin", "hash", UserRole.Admin);

        var response = await ClientWithToken(TokenFor(admin)).GetAsync("/test/auth/admin");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Token_expirado_e_recusado()
    {
        var settings = factory.Services.GetRequiredService<IOptions<JwtSettings>>();
        var yesterday = new FixedClock(DateTime.UtcNow.AddDays(-1));
        var token = new JwtTokenService(settings, yesterday).Generate(new User("aluna@saea.ufrrj.br", "Aluna", "hash", UserRole.Member)).Token;

        var response = await ClientWithToken(token).GetAsync("/test/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_assinado_com_outra_chave_e_recusado()
    {
        var other = Options.Create(new JwtSettings { Secret = "outra-chave-qualquer-com-mais-de-32-bytes" });
        var token = new JwtTokenService(other, new FixedClock(DateTime.UtcNow)).Generate(new User("aluna@saea.ufrrj.br", "Aluna", "hash", UserRole.Member)).Token;

        var response = await ClientWithToken(token).GetAsync("/test/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
        public TimeZoneInfo BusinessTimeZone => TimeZoneInfo.Utc;
    }
}
