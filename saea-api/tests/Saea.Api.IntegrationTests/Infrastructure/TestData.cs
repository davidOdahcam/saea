using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Domain.Blocks.Entities;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using Saea.Domain.Users.Entities;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Infrastructure;

public sealed record TestStructure(
    Guid BuildingId,
    string BuildingCode,
    Guid FloorId,
    Guid CabinId,
    Guid ReadingRoomId,
    Guid ReservableDeskId,
    Guid OtherReservableDeskId,
    Guid StaffDeskId,
    Guid CabinDeskId);

public static class TestData
{
    public const string DefaultPassword = "Senha@123";

    /// <summary>
    /// Sem <paramref name="buildingId"/>, o gestor ganha um edifício vazio só seu, o que serve para os
    /// testes em que ele não deve alcançar a estrutura do teste.
    /// </summary>
    public static async Task<User> CreateUserAsync(this SaeaApiFactory factory, UserRole role = UserRole.Member, bool active = true, string password = DefaultPassword, Guid? buildingId = null)
    {
        if (role == UserRole.Manager)
            buildingId ??= (await factory.CreateBuildingAsync()).Id;

        using var scope = factory.Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var user = new User($"{Guid.NewGuid():N}@saea.ufrrj.br", "Pessoa de Teste", hasher.Hash(password), role, buildingId);
        if (!active) user.Deactivate();

        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public static async Task<HttpClient> CreateClientAsync(this SaeaApiFactory factory, UserRole role = UserRole.Member, Guid? buildingId = null)
        => factory.CreateClientFor(await factory.CreateUserAsync(role, buildingId: buildingId));

    public static async Task<Building> CreateBuildingAsync(this SaeaApiFactory factory)
    {
        var code = "E" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var building = new Building(code, $"Edifício {code}");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        db.Buildings.Add(building);
        await db.SaveChangesAsync();
        return building;
    }

    public static HttpClient CreateClientFor(this SaeaApiFactory factory, User user)
    {
        var token = factory.Services.GetRequiredService<IJwtTokenService>().Generate(user).Token;
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<TestStructure> CreateStructureAsync(this SaeaApiFactory factory)
    {
        var code = "T" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var building = new Building(code, $"Edifício {code}");
        foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday })
            building.SetOperatingHours(day, new TimeOnly(8, 0), new TimeOnly(20, 0));

        var floor = building.AddFloor($"{code}01", "Andar de teste", 1, "teste");
        var cabin = floor.AddRoom($"ROOM-{code}C1", "Cabine de estudo", isReservable: true, capacity: 4);
        var cabinDesk = cabin.AddDesk($"DESK-{code}-C0001", "", isReservable: false);
        var reading = floor.AddRoom($"ROOM-{code}L1", "Sala de leitura", isReservable: false, capacity: 20);
        var desk = reading.AddDesk($"DESK-{code}-00001", "", isReservable: true);
        var otherDesk = reading.AddDesk($"DESK-{code}-00002", "", isReservable: true);
        var staffDesk = reading.AddDesk($"DESK-{code}-00003", "", isReservable: false);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        db.Buildings.Add(building);
        await db.SaveChangesAsync();

        return new TestStructure(building.Id, code, floor.Id, cabin.Id, reading.Id, desk.Id, otherDesk.Id, staffDesk.Id, cabinDesk.Id);
    }

    public static async Task<Block> CreateBlockAsync(this SaeaApiFactory factory, BlockTargetType type, Guid targetId, TimeRange period, string reason = "Manutenção")
    {
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        var block = Block.For(type, targetId, period, reason, manager.Id);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        db.Blocks.Add(block);
        await db.SaveChangesAsync();
        return block;
    }

    public static async Task<Reservation> CreateReservationAsync(
        this SaeaApiFactory factory, Guid userId, ResourceType type, Guid resourceId, TimeRange period, bool approved = false, DateTime? checkedInAt = null,
        DateTime? decidedAt = null)
    {
        var reservation = type == ResourceType.Room
            ? Reservation.ForRoom(userId, resourceId, period)
            : Reservation.ForDesk(userId, resourceId, period);
        if (approved)
        {
            var approvedAt = decidedAt ?? (period.Start <= DateTime.UtcNow ? period.Start.AddMinutes(-1) : DateTime.UtcNow);
            reservation.Approve((await factory.CreateUserAsync(UserRole.Manager)).Id, approvedAt);
        }

        using var scope = factory.Services.CreateScope();
        if (checkedInAt is { } at)
        {
            var attendance = scope.ServiceProvider.GetRequiredService<IOptions<ReservationPolicySettings>>().Value.Attendance;
            reservation.CheckIn(userId, at, attendance, scope.ServiceProvider.GetRequiredService<IDateTimeProvider>().BusinessTimeZone);
        }

        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation;
    }

    public static async Task<string> CheckInCodeAsync(this SaeaApiFactory factory, ResourceType type, Guid resourceId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();
        return type == ResourceType.Room
            ? await db.Rooms.Where(r => r.Id == resourceId).Select(r => r.CheckInCode).SingleAsync()
            : await db.Desks.Where(d => d.Id == resourceId).Select(d => d.CheckInCode).SingleAsync();
    }
}
