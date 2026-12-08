using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Microsoft.Extensions.DependencyInjection;
using Saea.CrossCutting.Json;

namespace Saea.IoC.Config;

public static class JsonConfig
{
    /// <summary>Textos acentuados saem sem escape (ex.: "Edifício", e não "Edif\u00EDcio").</summary>
    public static IMvcBuilder AddJsonConfig(this IMvcBuilder builder)
        => builder.AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Encoder = JavaScriptEncoder.Create(UnicodeRanges.All);
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
        });
}
