using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Application.Common.Settings;
using Saea.CrossCutting.Time;
using Saea.Domain.Common;
using Saea.Domain.Enums;
using Saea.Domain.Reservations;
using Saea.Domain.Reservations.Entities;
using Saea.Infra.Persistence;
using Saea.Infra.Persistence.Repositories;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class ReservationRepositoryTests(SaeaApiFactory factory)
{
    private static readonly DateTime Now = new(2026, 11, 3, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>Política padrão: check-in de 15 minutos antes até 15 minutos depois do início.</summary>
    private static readonly AttendancePolicy Attendance = new ReservationPolicySettings().Attendance;

    private static TimeRange At(int hour, int minute = 0, int durationMinutes = 60)
        => TimeRange.FromDuration(Now.Date.AddHours(hour).AddMinutes(minute), durationMinutes);

    private sealed class CommandCounter : DbCommandInterceptor
    {
        public int Count;

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            Count++;
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private SaeaDbContext NewContext(CommandCounter? counter = null)
    {
        var options = new DbContextOptionsBuilder<SaeaDbContext>().UseSqlServer(factory.ConnectionString);
        if (counter is not null) options.AddInterceptors(counter);
        return new SaeaDbContext(options.Options);
    }

    private async Task SaveAsync(params Reservation[] reservations)
    {
        await using var db = NewContext();
        db.Reservations.AddRange(reservations);
        await db.SaveChangesAsync();
    }

    private async Task<Reservation> ApprovedAsync(Reservation reservation)
    {
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        reservation.Approve(manager.Id, reservation.Period.Start.AddHours(-1));
        return reservation;
    }

    [Fact]
    public async Task Aprovada_ou_pendente_futura_sobreposta_conflita()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        await SaveAsync(
            await ApprovedAsync(Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(14))),
            Reservation.ForRoom(user.Id, structure.CabinId, At(14)));

        await using var db = NewContext();
        var repository = new ReservationRepository(db);
        Assert.True(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(14, 30), Now, Attendance));
        Assert.True(await repository.HasConflictAsync(ResourceType.Room, structure.CabinId, At(13, 30), Now, Attendance));
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.OtherReservableDeskId, At(14), Now, Attendance));
    }

    [Fact]
    public async Task Periodos_que_apenas_se_encostam_nao_conflitam()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        await SaveAsync(await ApprovedAsync(Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(14))));

        await using var db = NewContext();
        var repository = new ReservationRepository(db);
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(15), Now, Attendance));
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(13), Now, Attendance));
    }

    [Fact]
    public async Task Pendente_expirada_cancelada_ou_rejeitada_nao_ocupa_o_recurso()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        var expired = Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(11, durationMinutes: 120));
        var cancelled = Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(14));
        cancelled.Cancel(user.Id, Now, TimeSpan.FromHours(2));
        var rejected = Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(16));
        rejected.Reject(manager.Id, "Manutenção", Now);
        await SaveAsync(expired, cancelled, rejected);

        await using var db = NewContext();
        var repository = new ReservationRepository(db);
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(12, 30), Now, Attendance));
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(14), Now, Attendance));
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(16), Now, Attendance));
    }

    [Fact]
    public async Task Limite_conta_apenas_as_reservas_ativas_do_usuario()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var other = await factory.CreateUserAsync();
        var finished = await ApprovedAsync(Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(10)));
        var cancelled = Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(18));
        cancelled.Cancel(user.Id, Now, TimeSpan.FromHours(2));
        await SaveAsync(
            await ApprovedAsync(Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(14))),
            Reservation.ForRoom(user.Id, structure.CabinId, At(16)),
            Reservation.ForRoom(user.Id, structure.CabinId, At(11, durationMinutes: 120)),
            finished,
            cancelled,
            Reservation.ForDesk(other.Id, structure.OtherReservableDeskId, At(14)));

        await using var db = NewContext();
        Assert.Equal(2, await new ReservationRepository(db).CountActiveByUserAsync(user.Id, Now, Attendance));
    }

    [Fact]
    public async Task Ocupacao_do_andar_traz_salas_e_mesas_reservadas_em_uma_unica_consulta()
    {
        var structure = await factory.CreateStructureAsync();
        var otherFloor = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var cancelled = Reservation.ForDesk(user.Id, structure.OtherReservableDeskId, At(14));
        cancelled.Cancel(user.Id, Now, TimeSpan.FromHours(2));
        await SaveAsync(
            await ApprovedAsync(Reservation.ForRoom(user.Id, structure.CabinId, At(14))),
            Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(14, 30)),
            cancelled,
            Reservation.ForDesk(user.Id, otherFloor.ReservableDeskId, At(14)));

        var counter = new CommandCounter();
        await using var db = NewContext(counter);
        var occupied = await new ReservationRepository(db).ListOccupiedResourceIdsAsync(structure.FloorId, At(14, 30, 30), Now, Attendance);

        Assert.Equal(new HashSet<Guid> { structure.CabinId, structure.ReservableDeskId }, occupied);
        Assert.Equal(1, counter.Count);
    }

    [Fact]
    public async Task Nao_comparecimento_libera_o_horario_e_deixa_de_contar_no_limite()
    {
        var structure = await factory.CreateStructureAsync();
        var user = await factory.CreateUserAsync();
        var absent = await ApprovedAsync(Reservation.ForDesk(user.Id, structure.ReservableDeskId, At(11, 30, 120)));
        var waiting = await ApprovedAsync(Reservation.ForDesk(user.Id, structure.OtherReservableDeskId, At(11, 50, 120)));
        var attended = await ApprovedAsync(Reservation.ForRoom(user.Id, structure.CabinId, At(11, 30, 120)));
        attended.CheckIn(user.Id, At(11, 35).Start, Attendance, TimeZoneResolver.Resolve(TimeZoneResolver.BrasiliaId));
        await SaveAsync(absent, waiting, attended);

        await using var db = NewContext();
        var repository = new ReservationRepository(db);
        Assert.False(await repository.HasConflictAsync(ResourceType.Desk, structure.ReservableDeskId, At(12, 30), Now, Attendance));
        Assert.True(await repository.HasConflictAsync(ResourceType.Desk, structure.OtherReservableDeskId, At(12, 30), Now, Attendance));
        Assert.True(await repository.HasConflictAsync(ResourceType.Room, structure.CabinId, At(12, 30), Now, Attendance));
        Assert.Equal(2, await repository.CountActiveByUserAsync(user.Id, Now, Attendance));
        Assert.Equal(
            new HashSet<Guid> { structure.OtherReservableDeskId, structure.CabinId },
            await repository.ListOccupiedResourceIdsAsync(structure.FloorId, At(12, 30), Now, Attendance));
    }
}
