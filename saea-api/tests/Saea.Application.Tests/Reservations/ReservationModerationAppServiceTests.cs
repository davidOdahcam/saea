using FluentValidation;
using Microsoft.Extensions.Options;
using Saea.Application.Common.Security;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using static Saea.Application.Tests.Reservations.ReservationScenario;

namespace Saea.Application.Tests.Reservations;

public class ReservationModerationAppServiceTests
{
    private readonly ReservationScenario _s = new();
    private readonly FakeCurrentUser _manager = new(Guid.NewGuid());
    private readonly FakeManagementScope _scope;
    private readonly ListLogger<ReservationModerationAppService> _log = new();
    private readonly ReservationModerationAppService _service;

    public ReservationModerationAppServiceTests()
    {
        _scope = new FakeManagementScope(ManagementScope.ForBuilding(_s.Building.Id));
        _service = new ReservationModerationAppService(_s.Reservations, _s.Buildings, _s.Blocks, _s.UnitOfWork, _manager, _scope, _s.Clock, _s.Notifier, new DecisionRequestValidator(), new ApprovedReservationsQueryValidator(), Options.Create(_s.Policy), _log);
    }

    private Reservation AddPending(Guid resourceId, DateTime start, ResourceType type = ResourceType.Desk)
    {
        var period = TimeRange.FromDuration(start, 60);
        var reservation = type == ResourceType.Room ? Reservation.ForRoom(Guid.NewGuid(), resourceId, period) : Reservation.ForDesk(Guid.NewGuid(), resourceId, period);
        _s.Reservations.Add(reservation);
        return reservation;
    }

    [Fact]
    public async Task Fila_traz_os_pendentes_na_ordem_do_pedido_com_recurso_local_e_autor()
    {
        var first = AddPending(_s.Desk1.Id, Local(4, 10));
        var second = AddPending(_s.Cabin.Id, Local(3, 10), ResourceType.Room);
        _s.AddApproved(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(3, 14), 60));

        var pending = await _service.ListPendingAsync();

        Assert.Equal([first.Id, second.Id], pending.Select(r => r.Id));
        Assert.All(pending, r => Assert.Equal(ReservationStatus.Pending, r.Status));
        Assert.Equal(("Cabine de estudo", "Pavimento 1", "BCP"), (pending[1].ResourceName, pending[1].FloorName, pending[1].BuildingCode));
        Assert.Equal(("Pessoa de Teste", "pessoa@saea.ufrrj.br"), (pending[0].UserName, pending[0].UserEmail));
        Assert.Equal(first.UserId, pending[0].UserId);
    }

    [Fact]
    public async Task Gestor_so_ve_os_pedidos_e_as_aprovadas_do_seu_edificio()
    {
        var outside = _s.AddDeskInAnotherBuilding();
        var mine = AddPending(_s.Desk1.Id, Local(3, 10));
        AddPending(outside.Id, Local(3, 10));
        var approvedHere = _s.AddApproved(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(3, 14), 60));
        _s.AddApproved(Guid.NewGuid(), outside.Id, TimeRange.FromDuration(Local(4, 14), 60));

        var pending = await _service.ListPendingAsync();
        var approved = await _service.ListApprovedAsync(new ApprovedReservationsQuery(null, null));

        Assert.Equal([mine.Id], pending.Select(r => r.Id));
        Assert.Equal([approvedHere.Id], approved.Select(r => r.Id));
    }

    [Fact]
    public async Task Administrador_ve_os_pedidos_de_todos_os_edificios()
    {
        _scope.Scope = ManagementScope.AllBuildings;
        var outside = _s.AddDeskInAnotherBuilding();
        var mine = AddPending(_s.Desk1.Id, Local(3, 10));
        var other = AddPending(outside.Id, Local(3, 11));

        var pending = await _service.ListPendingAsync();

        Assert.Equal([mine.Id, other.Id], pending.Select(r => r.Id));
        Assert.Equal(["BCP", "OUT"], pending.Select(r => r.BuildingCode));
    }

    [Fact]
    public async Task Gestor_nao_decide_pedido_de_outro_edificio()
    {
        var reservation = AddPending(_s.AddDeskInAnotherBuilding().Id, Local(3, 10));

        var approve = await Assert.ThrowsAsync<ForbiddenException>(() => _service.ApproveAsync(reservation.Id));
        var reject = await Assert.ThrowsAsync<ForbiddenException>(() => _service.RejectAsync(reservation.Id, new DecisionRequest("Fora do meu edifício")));

        Assert.Equal(ErrorCodes.BuildingNotManaged, approve.Code);
        Assert.Equal(ErrorCodes.BuildingNotManaged, reject.Code);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(0, _s.UnitOfWork.Saves);
        Assert.Empty(_s.Notifications.Items);
    }

    [Fact]
    public async Task Aprovar_registra_quem_decidiu_e_quando()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(3, 10));

        var approved = await _service.ApproveAsync(reservation.Id);

        Assert.Equal(ReservationStatus.Approved, approved.Status);
        Assert.Equal(_s.Clock.UtcNow, approved.DecidedAt);
        Assert.Equal(_manager.UserId, reservation.DecidedById);
        Assert.Equal(1, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Pedido_cujo_inicio_passou_nao_pode_ser_aprovado()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(2, 8, 30));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(reservation.Id));

        Assert.Equal(ErrorCodes.ReservationExpired, ex.Code);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(0, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task So_pedido_pendente_pode_ser_aprovado()
    {
        var approved = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(approved.Id));

        Assert.Equal(ErrorCodes.ReservationInvalidStatus, ex.Code);
    }

    [Fact]
    public async Task Aprovar_reserva_inexistente_resulta_em_nao_encontrado()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.ApproveAsync(Guid.NewGuid()));

        Assert.Equal(ErrorCodes.ReservationNotFound, ex.Code);
    }

    [Fact]
    public async Task Rejeitar_guarda_o_motivo_aparado()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(3, 10));

        var rejected = await _service.RejectAsync(reservation.Id, new DecisionRequest("  Mesa em manutenção  "));

        Assert.Equal(ReservationStatus.Rejected, rejected.Status);
        Assert.Equal("Mesa em manutenção", rejected.DecisionReason);
        Assert.Equal(_manager.UserId, reservation.DecidedById);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejeitar_sem_motivo_e_erro_de_validacao(string reason)
    {
        var reservation = AddPending(_s.Desk1.Id, Local(3, 10));

        await Assert.ThrowsAsync<ValidationException>(() => _service.RejectAsync(reservation.Id, new DecisionRequest(reason)));
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public async Task Motivo_acima_de_500_caracteres_e_recusado()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(3, 10));

        await Assert.ThrowsAsync<ValidationException>(() => _service.RejectAsync(reservation.Id, new DecisionRequest(new string('a', 501))));
    }

    [Fact]
    public async Task Pedido_expirado_nao_pode_ser_rejeitado()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(2, 8, 30));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RejectAsync(reservation.Id, new DecisionRequest("Fora do prazo")));

        Assert.Equal(ErrorCodes.ReservationExpired, ex.Code);
    }

    [Fact]
    public async Task Aprovadas_trazem_as_que_nao_terminaram_em_ordem_de_inicio()
    {
        var later = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(4, 10), 60));
        var sooner = _s.AddApproved(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(3, 10), 60));
        var ongoing = Reservation.ForRoom(Guid.NewGuid(), _s.Cabin.Id, TimeRange.FromDuration(Local(2, 8, 30), 60));
        ongoing.Approve(Guid.NewGuid(), Local(2, 8));
        _s.Reservations.Add(ongoing);
        var finished = Reservation.ForDesk(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(2, 8), 60));
        finished.Approve(Guid.NewGuid(), Local(2, 7));
        _s.Reservations.Add(finished);
        AddPending(_s.Desk2.Id, Local(3, 14));

        var approved = await _service.ListApprovedAsync(new ApprovedReservationsQuery(null, null));

        Assert.Equal([ongoing.Id, sooner.Id, later.Id], approved.Select(r => r.Id));
    }

    [Fact]
    public async Task Filtro_por_periodo_traz_as_que_tocam_o_intervalo()
    {
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));
        var wednesday = _s.AddApproved(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(4, 10), 60));

        var approved = await _service.ListApprovedAsync(new ApprovedReservationsQuery(Local(4, 0), Local(5, 0)));

        Assert.Equal([wednesday.Id], approved.Select(r => r.Id));
    }

    [Fact]
    public async Task Periodo_com_fim_antes_do_inicio_e_erro_de_validacao()
        => await Assert.ThrowsAsync<ValidationException>(() => _service.ListApprovedAsync(new ApprovedReservationsQuery(Local(5, 0), Local(4, 0))));

    [Fact]
    public async Task Revogar_a_aprovada_guarda_o_motivo_e_libera_o_recurso()
    {
        var approved = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        var revoked = await _service.RevokeAsync(approved.Id, new DecisionRequest("Evento da biblioteca"));

        Assert.Equal((ReservationStatus.Revoked, "Evento da biblioteca"), (revoked.Status, revoked.DecisionReason));
        Assert.Equal(_manager.UserId, approved.DecidedById);
        Assert.False(await _s.Reservations.HasConflictAsync(ResourceType.Desk, _s.Desk1.Id, approved.Period, _s.Clock.UtcNow, _s.Policy.Attendance));
    }

    [Fact]
    public async Task So_a_aprovada_que_nao_terminou_pode_ser_revogada()
    {
        var pending = AddPending(_s.Desk1.Id, Local(3, 10));
        var finished = Reservation.ForDesk(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(2, 7, 30), 60));
        finished.Approve(Guid.NewGuid(), Local(2, 7));
        _s.Reservations.Add(finished);

        var ofPending = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RevokeAsync(pending.Id, new DecisionRequest("Motivo")));
        var ofFinished = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RevokeAsync(finished.Id, new DecisionRequest("Motivo")));

        Assert.Equal(ErrorCodes.ReservationInvalidStatus, ofPending.Code);
        Assert.Equal(ErrorCodes.ReservationInvalidStatus, ofFinished.Code);
    }

    [Fact]
    public async Task Revogar_sem_motivo_e_erro_de_validacao()
    {
        var approved = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        await Assert.ThrowsAsync<ValidationException>(() => _service.RevokeAsync(approved.Id, new DecisionRequest("")));
        Assert.Equal(ReservationStatus.Approved, approved.Status);
    }

    [Fact]
    public async Task Pedido_cujo_inicio_passou_sai_da_fila()
    {
        var expired = AddPending(_s.Desk1.Id, Local(2, 8, 30));
        var waiting = AddPending(_s.Desk2.Id, Local(2, 9, 30));

        var pending = await _service.ListPendingAsync();

        Assert.Equal([waiting.Id], pending.Select(r => r.Id));
        Assert.Equal(ReservationStatus.Pending, expired.Status);
    }

    [Fact]
    public async Task Pedido_em_periodo_bloqueado_nao_pode_ser_aprovado()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(3, 10));
        _s.AddBlock(BlockTargetType.Building, _s.Building.Id, TimeRange.FromDuration(Local(3, 8), 600), "Biblioteca fechada");

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(reservation.Id));

        Assert.Equal(ErrorCodes.ReservationBlocked, ex.Code);
        Assert.Contains("Biblioteca fechada", ex.Message);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public async Task Pedido_expirado_e_recusado_como_expirado_mesmo_com_bloqueio()
    {
        var reservation = AddPending(_s.Desk1.Id, Local(2, 8, 30));
        _s.AddBlock(BlockTargetType.Building, _s.Building.Id, TimeRange.FromDuration(Local(2, 8), 600));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(reservation.Id));

        Assert.Equal(ErrorCodes.ReservationExpired, ex.Code);
    }

    [Fact]
    public async Task Decisao_fica_registrada_com_a_nova_situacao_e_o_gestor()
    {
        var pending = AddPending(_s.Desk1.Id, Local(4, 10));

        await _service.RejectAsync(pending.Id, new DecisionRequest("Sala em manutenção"));

        var entry = Assert.Single(_log.Entries);
        Assert.Equal("ReservationDecided", entry.EventId.Name);
        Assert.Equal(pending.Id, entry.Properties["ReservationId"]);
        Assert.Equal(ReservationStatus.Rejected, entry.Properties["Status"]);
        Assert.Equal(_manager.UserId, entry.Properties["ManagerId"]);
    }

    [Fact]
    public async Task Cada_decisao_registra_o_aviso_ao_autor_na_mesma_gravacao()
    {
        var toApprove = AddPending(_s.Desk1.Id, Local(3, 10));
        var toReject = AddPending(_s.Desk2.Id, Local(3, 10));
        var toRevoke = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(4, 10), 60));

        await _service.ApproveAsync(toApprove.Id);
        await _service.RejectAsync(toReject.Id, new DecisionRequest("Mesa em manutenção"));
        await _service.RevokeAsync(toRevoke.Id, new DecisionRequest("Evento da biblioteca"));

        Assert.Equal(
            [(toApprove.Id, NotificationType.ReservationApproved), (toReject.Id, NotificationType.ReservationRejected), (toRevoke.Id, NotificationType.ReservationRevoked)],
            _s.Notifications.Items.Select(n => (n.ReservationId, n.Type)));
        Assert.Contains("Motivo: Mesa em manutenção", _s.Notifications.Items[1].Body);
        Assert.Contains("Motivo: Evento da biblioteca", _s.Notifications.Items[2].Body);
        Assert.Equal(3, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Decisao_recusada_nao_registra_aviso()
    {
        var approved = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ApproveAsync(approved.Id));

        Assert.Empty(_s.Notifications.Items);
        Assert.Equal(0, _s.UnitOfWork.Saves);
    }
}
