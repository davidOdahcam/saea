using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Saea.Application.Common.Settings;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Users.Entities;
using Saea.Infra.Services;

namespace Saea.Application.Tests.Infra;

public class JwtTokenServiceTests
{
    private sealed class FixedClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
        public TimeZoneInfo BusinessTimeZone => TimeZoneInfo.Utc;
    }

    [Fact]
    public void Token_traz_identidade_papel_e_expira_conforme_configurado()
    {
        var now = new DateTime(2026, 10, 30, 12, 0, 0, DateTimeKind.Utc);
        var settings = Options.Create(new JwtSettings { Secret = "chave-de-teste-com-pelo-menos-32-bytes!!", ExpirationMinutes = 60 });
        var user = new User("gestor@saea.ufrrj.br", "Gestora da Biblioteca", "hash", UserRole.Manager, Guid.NewGuid());

        var token = new JwtTokenService(settings, new FixedClock(now)).Generate(user);

        Assert.Equal(now.AddMinutes(60), token.ExpiresAtUtc);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token.Token);
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal("gestor@saea.ufrrj.br", jwt.GetClaim("email").Value);
        Assert.Equal("Gestora da Biblioteca", jwt.GetClaim("name").Value);
        Assert.Equal("Manager", jwt.GetClaim("role").Value);
        Assert.Equal("SAEA", jwt.Issuer);
        Assert.Equal(now.AddMinutes(60), jwt.ValidTo);
    }
}
