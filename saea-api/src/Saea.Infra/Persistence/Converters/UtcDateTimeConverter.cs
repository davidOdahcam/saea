using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Saea.Infra.Persistence.Converters;

/// <summary>
/// O SQL Server não guarda o "Kind" de uma data: ao ler uma coluna datetime2, o
/// EF devolve <see cref="DateTimeKind.Unspecified"/>. Como todas as datas do
/// sistema são gravadas em UTC, este conversor as marca como UTC na leitura.
/// </summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
