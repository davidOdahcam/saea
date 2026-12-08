using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Settings;
using Saea.Infra;

namespace Saea.Application.Tests.Infra;

public class ReservationPolicySettingsTests
{
    private static ReservationPolicySettings Load(params (string Key, string Value)[] values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => $"{ReservationPolicySettings.SectionName}:{v.Key}", v => (string?)v.Value))
            .Build();
        using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ReservationPolicySettings>>().Value;
    }

    [Fact]
    public void Padrao_segue_duracao_limite_e_prazo_de_cancelamento_das_regras()
    {
        var settings = Load();

        Assert.Equal(30, settings.MinDurationMinutes);
        Assert.Equal(120, settings.MaxDurationMinutes);
        Assert.Equal(2, settings.MaxActivePerUser);
        Assert.Equal(TimeSpan.FromHours(2), settings.CancellationCutoff);
    }

    [Fact]
    public void Valores_podem_ser_alterados_pela_configuracao()
    {
        var settings = Load(("MaxDurationMinutes", "180"), ("MaxActivePerUser", "3"), ("CancellationCutoffMinutes", "60"));

        Assert.Equal(180, settings.MaxDurationMinutes);
        Assert.Equal(3, settings.MaxActivePerUser);
        Assert.Equal(TimeSpan.FromHours(1), settings.CancellationCutoff);
    }

    [Theory]
    [InlineData("MinDurationMinutes", "0")]
    [InlineData("MinDurationMinutes", "150")]
    [InlineData("MaxActivePerUser", "0")]
    [InlineData("CancellationCutoffMinutes", "-1")]
    public void Configuracao_invalida_e_recusada(string key, string value)
        => Assert.Throws<OptionsValidationException>(() => Load((key, value)));
}
