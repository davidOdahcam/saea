using Microsoft.Extensions.DependencyInjection;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Reservations.Repositories;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class UnitOfWorkTests(SaeaApiFactory factory)
{
    [Fact]
    public async Task Gravacao_que_viola_indice_unico_vira_conflito()
    {
        var existing = await factory.CreateUserAsync();
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        users.Add(new User(existing.Email, "Duplicado", "hash", UserRole.Member));

        var ex = await Assert.ThrowsAsync<ConflictException>(() => unitOfWork.SaveChangesAsync());
        Assert.Equal(ErrorCodes.DuplicateRecord, ex.Code);
    }

    [Fact]
    public async Task Decisoes_simultaneas_sobre_a_mesma_reserva_nao_se_sobrescrevem()
    {
        var structure = await factory.CreateStructureAsync();
        var member = await factory.CreateUserAsync();
        var manager = await factory.CreateUserAsync(UserRole.Manager);
        var reservation = await factory.CreateReservationAsync(member.Id, ResourceType.Desk, structure.ReservableDeskId, TestPeriods.WeekdayRange(10));
        using var managerScope = factory.Services.CreateScope();
        using var memberScope = factory.Services.CreateScope();
        var asManager = await managerScope.ServiceProvider.GetRequiredService<IReservationRepository>().GetByIdAsync(reservation.Id);
        var asMember = await memberScope.ServiceProvider.GetRequiredService<IReservationRepository>().GetByIdAsync(reservation.Id);

        asManager!.Approve(manager.Id, DateTime.UtcNow);
        await managerScope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        asMember!.Cancel(member.Id, DateTime.UtcNow, TimeSpan.FromHours(2));

        var ex = await Assert.ThrowsAsync<ConflictException>(() => memberScope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync());
        Assert.Equal(ErrorCodes.ConcurrentChange, ex.Code);
    }

    [Fact]
    public async Task Trava_exige_transacao_ativa()
    {
        using var scope = factory.Services.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.AcquireLockAsync("teste:sem-transacao"));
    }

    [Fact]
    public async Task Mesma_trava_e_concedida_a_uma_transacao_de_cada_vez()
    {
        var name = $"teste:{Guid.NewGuid()}";
        using var firstScope = factory.Services.CreateScope();
        using var secondScope = factory.Services.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var second = secondScope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var releaseFirst = new TaskCompletionSource();
        var firstHasLock = new TaskCompletionSource();

        var firstTransaction = first.ExecuteInTransactionAsync(async ct =>
        {
            await first.AcquireLockAsync(name, ct);
            firstHasLock.SetResult();
            await releaseFirst.Task;
            return true;
        });
        await firstHasLock.Task;

        var secondTransaction = second.ExecuteInTransactionAsync(async ct =>
        {
            await second.AcquireLockAsync(name, ct);
            return true;
        });

        await Task.Delay(500);
        Assert.False(secondTransaction.IsCompleted);

        releaseFirst.SetResult();
        Assert.True(await firstTransaction);
        Assert.True(await secondTransaction.WaitAsync(TimeSpan.FromSeconds(5)));
    }
}
