using FluentValidation;
using Microsoft.Extensions.Options;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using static Saea.Application.Tests.Reservations.ReservationScenario;

namespace Saea.Application.Tests.Reservations;

public class ReservationAppServiceTests
{
    private readonly ReservationScenario _s = new();
    private readonly FakeCurrentUser _user = new(Guid.NewGuid());
    private readonly ListLogger<ReservationAppService> _log = new();
    private readonly ReservationAppService _service;

    public ReservationAppServiceTests()
    {
        _service = new ReservationAppService(_s.Reservations, _s.Buildings, _s.Blocks, _s.UnitOfWork, _s.PeriodRules, _user, _s.Clock,
            Options.Create(_s.Policy), new CreateReservationRequestValidator(), new CheckInRequestValidator(), _log);
    }

    private Task<ReservationResponse> CreateAsync(ResourceType type, Guid resourceId, DateTime? start = null, int duration = 60, string? notes = null)
        => _service.CreateAsync(new CreateReservationRequest(type, resourceId, start ?? Local(3, 10), duration, notes));

    [Fact]
    public async Task Reserva_de_mesa_nasce_pendente_com_os_dados_do_recurso()
    {
        var response = await CreateAsync(ResourceType.Desk, _s.Desk1.Id, notes: "  Estudo para a prova  ");

        var saved = Assert.Single(_s.Reservations.Items);
        Assert.Equal(1, _s.UnitOfWork.Saves);
        Assert.Equal(_user.UserId, saved.UserId);
        Assert.Equal(saved.Id, response.Id);
        Assert.Equal(ResourceType.Desk, response.ResourceType);
        Assert.Equal(_s.Desk1.Id, response.ResourceId);
        Assert.Equal("DESK-RDAF-00005", response.ResourceExternalId);
        Assert.Equal("Acervo/Leitura", response.RoomName);
        Assert.Equal("Pavimento 1", response.FloorName);
        Assert.Equal(("BCP", "Biblioteca Central"), (response.BuildingCode, response.BuildingName));
        Assert.Equal((Local(3, 10), Local(3, 11)), (response.Start, response.End));
        Assert.Equal(ReservationStatus.Pending, response.Status);
        Assert.Equal("Estudo para a prova", response.Notes);
        Assert.True(response.CanCancel);
    }

    [Fact]
    public async Task Sala_reservavel_e_reservada_inteira()
    {
        var response = await CreateAsync(ResourceType.Room, _s.Cabin.Id);

        Assert.Equal(ResourceType.Room, response.ResourceType);
        Assert.Equal(("Cabine de estudo", "Cabine de estudo"), (response.ResourceName, response.RoomName));
        Assert.Equal(_s.Cabin.Id, Assert.Single(_s.Reservations.Items).RoomId);
    }

    [Fact]
    public async Task Recurso_inexistente_nao_e_encontrado()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => CreateAsync(ResourceType.Desk, Guid.NewGuid()));

        Assert.Equal(ErrorCodes.ResourceNotFound, ex.Code);
        Assert.Equal("Mesa não encontrada.", ex.Message);
    }

    [Fact]
    public async Task Tipo_diferente_do_recurso_nao_o_encontra()
        => await Assert.ThrowsAsync<NotFoundException>(() => CreateAsync(ResourceType.Room, _s.Desk1.Id));

    [Fact]
    public async Task So_unidades_reservaveis_aceitam_reserva()
    {
        var staffDesk = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.StaffDesk.Id));
        var cabinDesk = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.CabinDesk.Id));
        var readingRoom = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Room, _s.ReadingRoom.Id));

        Assert.All([staffDesk, cabinDesk, readingRoom], ex => Assert.Equal(ErrorCodes.ResourceNotReservable, ex.Code));
        Assert.Empty(_s.Reservations.Items);
    }

    [Fact]
    public async Task Terceira_reserva_ativa_ultrapassa_o_limite()
    {
        await CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 10));
        await CreateAsync(ResourceType.Desk, _s.Desk2.Id, Local(4, 10));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Room, _s.Cabin.Id, Local(5, 10)));

        Assert.Equal(ErrorCodes.ReservationLimitReached, ex.Code);
        Assert.Equal(2, ex.Args[0]);
        Assert.Equal(2, _s.Reservations.Items.Count);
    }

    [Fact]
    public async Task Pendente_expirada_e_reservas_encerradas_nao_contam_no_limite()
    {
        var userId = _user.UserId!.Value;
        _s.Reservations.Add(Reservation.ForDesk(userId, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 8, 30), 60)));
        var cancelled = Reservation.ForDesk(userId, _s.Desk2.Id, TimeRange.FromDuration(Local(3, 14), 60));
        cancelled.Cancel(userId, _s.Clock.UtcNow, _s.Policy.CancellationCutoff);
        _s.Reservations.Add(cancelled);
        var finished = Reservation.ForDesk(userId, _s.Desk2.Id, TimeRange.FromDuration(Local(2, 8), 60));
        finished.Approve(Guid.NewGuid(), Local(2, 7));
        _s.Reservations.Add(finished);
        _s.AddApproved(userId, _s.Desk1.Id, TimeRange.FromDuration(Local(3, 8), 60));

        await CreateAsync(ResourceType.Room, _s.Cabin.Id, Local(4, 10));

        Assert.Equal(5, _s.Reservations.Items.Count);
    }

    [Fact]
    public async Task Limite_segue_a_politica_configurada()
    {
        _s.Policy.MaxActivePerUser = 1;
        await CreateAsync(ResourceType.Desk, _s.Desk1.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.Desk2.Id));

        Assert.Equal(ErrorCodes.ReservationLimitReached, ex.Code);
    }

    [Fact]
    public async Task Horario_sobreposto_a_reserva_ativa_resulta_em_conflito()
    {
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));
        _s.Reservations.Add(Reservation.ForRoom(Guid.NewGuid(), _s.Cabin.Id, TimeRange.FromDuration(Local(3, 10), 120)));

        var desk = await Assert.ThrowsAsync<ConflictException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 10, 30)));
        var cabin = await Assert.ThrowsAsync<ConflictException>(() => CreateAsync(ResourceType.Room, _s.Cabin.Id, Local(3, 11, 30)));

        Assert.Equal(ErrorCodes.ReservationConflict, desk.Code);
        Assert.Equal(ErrorCodes.ReservationConflict, cabin.Code);
        Assert.Equal(0, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Reserva_que_apenas_encosta_em_outra_nao_conflita()
    {
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        await CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 11));
        await CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 9));

        Assert.Equal(3, _s.Reservations.Items.Count);
    }

    [Fact]
    public async Task Pendente_expirada_nao_bloqueia_o_recurso()
    {
        _s.Clock.UtcNow = Local(3, 10, 15);
        _s.Reservations.Add(Reservation.ForDesk(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 120)));

        await CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 11));

        Assert.Equal(2, _s.Reservations.Items.Count);
    }

    /// <summary>Aprovada das 10h às 12h sem check-in: a janela de check-in fecha às 10:15.</summary>
    private Reservation AddAbsent(Guid userId)
    {
        var absent = Reservation.ForDesk(userId, _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 120));
        absent.Approve(Guid.NewGuid(), Local(3, 9));
        _s.Reservations.Add(absent);
        return absent;
    }

    [Fact]
    public async Task Nao_comparecimento_libera_o_restante_do_horario()
    {
        AddAbsent(Guid.NewGuid());

        _s.Clock.UtcNow = Local(3, 10, 10);
        var stillHeld = await Assert.ThrowsAsync<ConflictException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 11)));
        Assert.Equal(ErrorCodes.ReservationConflict, stillHeld.Code);

        _s.Clock.UtcNow = Local(3, 10, 20);
        await CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 11));

        Assert.Equal(2, _s.Reservations.Items.Count);
    }

    [Fact]
    public async Task Nao_comparecimento_deixa_de_contar_no_limite()
    {
        _s.Policy.MaxActivePerUser = 1;
        AddAbsent(_user.UserId!.Value);
        _s.Clock.UtcNow = Local(3, 10, 20);

        await CreateAsync(ResourceType.Room, _s.Cabin.Id, Local(4, 10));

        Assert.Equal(2, _s.Reservations.Items.Count);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(150)]
    public async Task Duracao_fora_da_politica_e_recusada(int duration)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, duration: duration));

        Assert.Equal(ErrorCodes.ReservationInvalidDuration, ex.Code);
        Assert.Equal("A duração deve ser de 30 a 120 minutos.", ex.Message);
    }

    [Fact]
    public async Task Duracao_maxima_segue_a_politica_configurada()
    {
        _s.Policy.MaxDurationMinutes = 180;

        var response = await CreateAsync(ResourceType.Desk, _s.Desk1.Id, duration: 150);

        Assert.Equal(Local(3, 12, 30), response.End);
    }

    [Theory]
    [InlineData(10, 15, ErrorCodes.ReservationSlot)]
    [InlineData(20, 0, ErrorCodes.ReservationOutsideHours)]
    public async Task Periodo_fora_das_regras_do_edificio_e_recusado(int hour, int minute, string code)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, hour, minute)));

        Assert.Equal(code, ex.Code);
    }

    [Fact]
    public async Task Inicio_sem_a_antecedencia_minima_e_recusado()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(2, 9)));

        Assert.Equal(ErrorCodes.ReservationAdvance, ex.Code);
    }

    [Fact]
    public async Task Observacoes_acima_do_limite_sao_erro_de_validacao()
        => await Assert.ThrowsAsync<ValidationException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, notes: new string('a', Reservation.MaxNotesLength + 1)));

    [Fact]
    public async Task Limite_e_conflito_sao_verificados_numa_transacao_com_travas_do_usuario_e_do_recurso()
    {
        await CreateAsync(ResourceType.Desk, _s.Desk1.Id);

        Assert.Equal(1, _s.UnitOfWork.Transactions);
        Assert.Equal([$"reservation:user:{_user.UserId}", $"reservation:desk:{_s.Desk1.Id}"], _s.UnitOfWork.Locks);
    }

    [Fact]
    public async Task Lista_somente_as_reservas_do_usuario_com_a_situacao_atual()
    {
        var userId = _user.UserId!.Value;
        var expired = Reservation.ForDesk(userId, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 8, 30), 60));
        var future = Reservation.ForRoom(userId, _s.Cabin.Id, TimeRange.FromDuration(Local(3, 10), 60));
        _s.Reservations.Add(expired);
        _s.Reservations.Add(future);
        var soon = _s.AddApproved(userId, _s.Desk2.Id, TimeRange.FromDuration(Local(2, 10), 60));
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 14), 60));

        var mine = await _service.ListMineAsync();

        Assert.Equal([future.Id, soon.Id, expired.Id], mine.Select(r => r.Id));
        Assert.Equal([ReservationStatus.Pending, ReservationStatus.Approved, ReservationStatus.Expired], mine.Select(r => r.Status));
        Assert.Equal([true, false, false], mine.Select(r => r.CanCancel));
        Assert.Equal("Cabine de estudo", mine[0].ResourceName);
    }

    [Fact]
    public async Task Autor_cancela_a_propria_reserva_pendente()
    {
        var created = await CreateAsync(ResourceType.Desk, _s.Desk1.Id);

        var cancelled = await _service.CancelAsync(created.Id);

        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.False(cancelled.CanCancel);
        Assert.Equal(ReservationStatus.Cancelled, Assert.Single(_s.Reservations.Items).Status);
        Assert.Equal(2, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Reserva_de_outra_pessoa_nao_pode_ser_cancelada()
    {
        var others = _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        var ex = await Assert.ThrowsAsync<ForbiddenException>(() => _service.CancelAsync(others.Id));

        Assert.Equal(ErrorCodes.ReservationNotOwner, ex.Code);
        Assert.Equal(ReservationStatus.Approved, others.Status);
    }

    [Fact]
    public async Task Aprovada_perto_do_inicio_nao_pode_ser_cancelada()
    {
        var soon = _s.AddApproved(_user.UserId!.Value, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 10), 60));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CancelAsync(soon.Id));

        Assert.Equal(ErrorCodes.ReservationCancelDeadline, ex.Code);
        Assert.Equal(0, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Cancelar_reserva_inexistente_resulta_em_nao_encontrado()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.CancelAsync(Guid.NewGuid()));

        Assert.Equal(ErrorCodes.ReservationNotFound, ex.Code);
    }

    [Fact]
    public async Task Pedido_sem_usuario_autenticado_e_recusado()
    {
        _user.UserId = null;

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id));

        Assert.Equal(ErrorCodes.Unauthenticated, ex.Code);
    }

    [Fact]
    public async Task Recurso_bloqueado_nao_aceita_reserva()
    {
        _s.AddBlock(BlockTargetType.Room, _s.ReadingRoom.Id, TimeRange.FromDuration(Local(3, 8), 240), "Inventário do acervo");

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id, Local(3, 10)));

        Assert.Equal(ErrorCodes.ReservationBlocked, ex.Code);
        Assert.Equal("Este recurso está bloqueado nesse período: Inventário do acervo", ex.Message);
        Assert.Empty(_s.Reservations.Items);
    }

    [Fact]
    public async Task Solicitacao_fica_registrada_com_a_reserva_o_usuario_e_o_recurso()
    {
        var response = await CreateAsync(ResourceType.Desk, _s.Desk1.Id);

        var entry = Assert.Single(_log.Entries);
        Assert.Equal("ReservationRequested", entry.EventId.Name);
        Assert.Equal(response.Id, entry.Properties["ReservationId"]);
        Assert.Equal(_user.UserId, entry.Properties["UserId"]);
        Assert.Equal(_s.Desk1.Id, entry.Properties["ResourceId"]);
    }

    /// <summary>Grava uma reserva de mesa aprovada na véspera do início, o que permite períodos no passado.</summary>
    private Reservation AddApprovedBefore(Guid userId, Guid deskId, TimeRange period)
    {
        var reservation = Reservation.ForDesk(userId, deskId, period);
        reservation.Approve(Guid.NewGuid(), period.Start.AddDays(-1));
        _s.Reservations.Add(reservation);
        return reservation;
    }

    private void AddNoShows(params int[] octoberDays)
    {
        foreach (var day in octoberDays)
            AddApprovedBefore(_user.UserId!.Value, _s.Desk2.Id, TimeRange.FromDuration(new DateTime(2026, 10, day, 13, 0, 0, DateTimeKind.Utc), 60));
    }

    [Fact]
    public async Task Check_in_pelo_qr_code_confirma_a_reserva_aprovada_do_recurso()
    {
        var reservation = _s.AddApproved(_user.UserId!.Value, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 9, 10), 60));

        var response = await _service.CheckInAsync(new CheckInRequest($"  {_s.Desk1.CheckInCode}  "));

        Assert.Equal(reservation.Id, response.Id);
        Assert.Equal(ReservationStatus.InProgress, response.Status);
        Assert.Equal(_s.Clock.UtcNow, response.CheckedInAt);
        Assert.Equal((Local(2, 8, 55), Local(2, 9, 25)), (response.CheckInOpensAt, response.CheckInClosesAt));
        Assert.Equal(1, _s.UnitOfWork.Saves);
        var entry = Assert.Single(_log.Entries);
        Assert.Equal("ReservationCheckedIn", entry.EventId.Name);
        Assert.Equal(reservation.Id, entry.Properties["ReservationId"]);
    }

    [Fact]
    public async Task Codigo_de_check_in_desconhecido_nao_e_encontrado()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.CheckInAsync(new CheckInRequest("codigo-que-nao-existe")));

        Assert.Equal(ErrorCodes.CheckInCodeNotFound, ex.Code);
    }

    [Fact]
    public async Task Check_in_sem_reserva_do_usuario_no_recurso_e_recusado()
    {
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(2, 9, 10), 60));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CheckInAsync(new CheckInRequest(_s.Desk1.CheckInCode)));

        Assert.Equal(ErrorCodes.CheckInNoReservation, ex.Code);
        Assert.Equal(0, _s.UnitOfWork.Saves);
    }

    [Fact]
    public async Task Check_in_vale_para_a_reserva_cuja_janela_esta_aberta()
    {
        _s.Clock.UtcNow = Local(2, 9, 20);
        var current = AddApprovedBefore(_user.UserId!.Value, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 8, 30), 60));
        current.CheckIn(_user.UserId!.Value, Local(2, 8, 25), _s.Policy.Attendance, _s.Clock.BusinessTimeZone);
        var next = AddApprovedBefore(_user.UserId!.Value, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 9, 30), 60));

        var response = await _service.CheckInAsync(new CheckInRequest(_s.Desk1.CheckInCode));

        Assert.Equal(next.Id, response.Id);
        Assert.Equal(Local(2, 9, 20), next.CheckedInAt);
    }

    [Fact]
    public async Task Check_in_antes_da_janela_informa_quando_ela_abre()
    {
        _s.AddApproved(_user.UserId!.Value, _s.Desk1.Id, TimeRange.FromDuration(Local(2, 10, 0), 60));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.CheckInAsync(new CheckInRequest(_s.Desk1.CheckInCode)));

        Assert.Equal(ErrorCodes.CheckInNotOpen, ex.Code);
        Assert.Equal("O check-in desta reserva abre às 09:45, 15 minutos antes do início.", ex.Message);
    }

    [Fact]
    public async Task Membro_suspenso_por_nao_comparecimento_nao_faz_novas_reservas()
    {
        AddNoShows(26, 27, 28);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateAsync(ResourceType.Desk, _s.Desk1.Id));

        Assert.Equal(ErrorCodes.UserSuspended, ex.Code);
        Assert.Equal("Suas novas reservas estão suspensas até 04/11 às 10:15, por 3 não comparecimentos nos últimos 30 dias.", ex.Message);
        Assert.Equal(3, _s.Reservations.Items.Count);
        Assert.Equal("ReservationRefusedBySuspension", Assert.Single(_log.Entries).EventId.Name);
    }

    [Fact]
    public async Task Abaixo_do_limite_de_faltas_o_membro_continua_reservando()
    {
        AddNoShows(27, 28);

        var response = await CreateAsync(ResourceType.Desk, _s.Desk1.Id);

        Assert.Equal(ReservationStatus.Pending, response.Status);
    }

    [Fact]
    public async Task Situacao_de_comparecimento_traz_as_faltas_a_politica_e_a_suspensao()
    {
        AddNoShows(20, 27);
        var below = await _service.GetStandingAsync();
        Assert.Equal(new AttendanceStandingResponse(2, 3, 30, 7, null), below);

        AddNoShows(28);
        var suspended = await _service.GetStandingAsync();
        Assert.Equal(3, suspended.RecentNoShows);
        Assert.Equal(new DateTime(2026, 11, 4, 13, 15, 0, DateTimeKind.Utc), suspended.SuspendedUntil);
    }
}
