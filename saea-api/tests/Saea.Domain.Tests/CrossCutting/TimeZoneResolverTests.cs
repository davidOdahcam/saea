using Saea.CrossCutting.Time;

namespace Saea.Domain.Tests.CrossCutting;

public class TimeZoneResolverTests
{
    [Theory]
    [InlineData("2026-10-30T21:30:00", "2026-10-30T18:30:00")]
    [InlineData("2027-01-15T15:00:00", "2027-01-15T12:00:00")]
    public void Horario_de_brasilia_fica_tres_horas_atras_do_utc(string utc, string esperado)
    {
        var zone = TimeZoneResolver.Resolve(TimeZoneResolver.BrasiliaId);

        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(DateTime.Parse(utc), DateTimeKind.Utc), zone);

        Assert.Equal(DateTime.Parse(esperado), local);
    }

    [Fact]
    public void Fuso_inexistente_lanca_excecao()
        => Assert.Throws<TimeZoneNotFoundException>(() => TimeZoneResolver.Resolve("Fuso/Inexistente"));
}
