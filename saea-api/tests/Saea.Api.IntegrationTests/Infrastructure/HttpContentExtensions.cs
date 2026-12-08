using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Saea.Api.IntegrationTests.Infrastructure;

public static class HttpContentExtensions
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> ReadJsonAsync<T>(this HttpContent content)
        => await content.ReadFromJsonAsync<T>(JsonOptions) ?? throw new InvalidOperationException("Resposta sem corpo.");
}
