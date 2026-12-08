using System.Text.Json;
using Saea.CrossCutting.Json;

namespace Saea.Domain.Tests.CrossCutting;

public class UtcDateTimeJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new() { Converters = { new UtcDateTimeJsonConverter() } };

    [Fact]
    public void Data_sem_fuso_e_escrita_como_utc_com_sufixo_z()
    {
        var json = JsonSerializer.Serialize(new DateTime(2026, 10, 30, 13, 0, 0, DateTimeKind.Unspecified), Options);

        Assert.Equal("\"2026-10-30T13:00:00Z\"", json);
    }

    [Fact]
    public void Data_com_deslocamento_e_convertida_para_utc_na_leitura()
    {
        var value = JsonSerializer.Deserialize<DateTime>("\"2026-10-30T10:00:00-03:00\"", Options);

        Assert.Equal(DateTimeKind.Utc, value.Kind);
        Assert.Equal(new DateTime(2026, 10, 30, 13, 0, 0, DateTimeKind.Utc), value);
    }

    [Fact]
    public void Data_sem_fuso_e_lida_como_utc()
    {
        var value = JsonSerializer.Deserialize<DateTime>("\"2026-10-30T13:00:00\"", Options);

        Assert.Equal(DateTimeKind.Utc, value.Kind);
        Assert.Equal(13, value.Hour);
    }
}
