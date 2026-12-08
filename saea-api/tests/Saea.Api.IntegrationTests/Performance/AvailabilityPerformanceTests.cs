using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Common.Interfaces;
using Saea.Application.Reservations;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using Saea.Infra.Persistence;
using Xunit.Abstractions;
using static Saea.Api.IntegrationTests.Infrastructure.TestPeriods;

namespace Saea.Api.IntegrationTests.Performance;

/// <summary>
/// No andar mais denso da carga inicial, o BCP02 (81 recursos reserváveis). Usa um banco próprio no
/// mesmo contêiner, para ter a carga inicial real.
/// </summary>
[Collection(nameof(ApiCollection))]
public class AvailabilityPerformanceTests(SaeaApiFactory factory, ITestOutputHelper output)
{
    private const int Warmup = 5;
    private const int Samples = 50;
    private static readonly int[] StartHours = [8, 11, 14, 17];

    [Fact]
    public async Task Disponibilidade_do_andar_mais_denso_responde_em_menos_de_1_segundo_no_p95()
    {
        var connection = factory.ConnectionStringFor("SaeaPerformanceTests");
        await using var api = factory.WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:SaeaDb", connection));
        _ = api.Services;
        await RunSeedAsync(connection);

        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        var floor = await db.Floors.Include(f => f.Rooms).ThenInclude(r => r.Desks).SingleAsync(f => f.Code == "BCP02");
        var member = await db.Users.SingleAsync(u => u.Email == "aluno@saea.ufrrj.br");
        var manager = await db.Users.SingleAsync(u => u.Email == "gestor@saea.ufrrj.br");
        var reservations = await LoadReservationsAsync(db, floor.Rooms, member.Id, manager.Id);

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", api.Services.GetRequiredService<IJwtTokenService>().Generate(member).Token);
        var url = $"/api/buildings/{floor.BuildingId}/floors/{floor.Id}/availability";
        var query = new AvailabilityRequest(Weekday(14), 60);

        var first = await client.PostAsJsonAsync(url, query, HttpContentExtensions.JsonOptions);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var availability = await first.Content.ReadJsonAsync<FloorAvailabilityResponse>();
        Assert.Equal(81, availability.Resources.Count);
        Assert.Contains(availability.Resources, r => !r.Available);

        for (var i = 1; i < Warmup; i++)
            (await client.PostAsJsonAsync(url, query, HttpContentExtensions.JsonOptions)).EnsureSuccessStatusCode();

        var timings = new List<double>(Samples);
        for (var i = 0; i < Samples; i++)
        {
            var stopwatch = Stopwatch.StartNew();
            var response = await client.PostAsJsonAsync(url, query, HttpContentExtensions.JsonOptions);
            await response.Content.ReadAsByteArrayAsync();
            stopwatch.Stop();
            response.EnsureSuccessStatusCode();
            timings.Add(stopwatch.Elapsed.TotalMilliseconds);
        }

        timings.Sort();
        var p50 = Percentile(timings, 0.50);
        var p95 = Percentile(timings, 0.95);
        output.WriteLine($"BCP02, 81 recursos, {reservations} reservas no banco: p50 {p50:F1} ms, p95 {p95:F1} ms, máximo {timings[^1]:F1} ms em {Samples} consultas.");
        Assert.True(p95 < 1000, $"p95 de {p95:F1} ms, acima da meta de 1 s.");
    }

    private static async Task<int> LoadReservationsAsync(SaeaDbContext db, IEnumerable<Room> rooms, Guid memberId, Guid managerId)
    {
        var resources = rooms.Where(r => r.IsReservable).Select(r => (Type: ResourceType.Room, r.Id))
            .Concat(rooms.SelectMany(r => r.Desks).Where(d => d.IsReservable).Select(d => (Type: ResourceType.Desk, d.Id)))
            .ToList();
        Assert.Equal(81, resources.Count);

        var mornings = Enumerable.Range(2, 20).Select(days => Weekday(8, 0, days)).Distinct().Take(12).ToList();
        var now = DateTime.UtcNow;
        var count = 0;
        foreach (var morning in mornings)
        {
            foreach (var (resource, index) in resources.Select((resource, index) => (resource, index)))
            {
                foreach (var hour in StartHours)
                {
                    var period = TimeRange.FromDuration(morning.AddHours(hour - 8), 90);
                    var reservation = resource.Type == ResourceType.Room
                        ? Reservation.ForRoom(memberId, resource.Id, period)
                        : Reservation.ForDesk(memberId, resource.Id, period);
                    if ((index + hour) % 3 != 0)
                        reservation.Approve(managerId, now);
                    db.Reservations.Add(reservation);
                    count++;
                }
            }
        }

        await db.SaveChangesAsync();
        return count;
    }

    private static async Task RunSeedAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        foreach (var file in new[] { "seed.sql", "BCP01.sql", "BCP02.sql" })
        {
            await using var command = new SqlCommand(await File.ReadAllTextAsync(RepositoryPaths.SqlScript(file)), connection) { CommandTimeout = 120 };
            await command.ExecuteNonQueryAsync();
        }
    }

    private static double Percentile(List<double> sorted, double percentile)
        => sorted[Math.Max(0, (int)Math.Ceiling(percentile * sorted.Count) - 1)];
}
