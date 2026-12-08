using FluentValidation;
using Microsoft.Extensions.Options;
using Saea.Application.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Reservations.Entities;
using static Saea.Application.Tests.Reservations.ReservationScenario;

namespace Saea.Application.Tests.Reservations;

public class AvailabilityAppServiceTests
{
    private readonly ReservationScenario _s = new();
    private readonly AvailabilityAppService _service;

    public AvailabilityAppServiceTests()
    {
        _service = new AvailabilityAppService(_s.Buildings, _s.Floors, _s.Reservations, _s.Blocks, _s.PeriodRules, _s.Clock, Options.Create(_s.Policy), new AvailabilityRequestValidator());
    }

    private Task<FloorAvailabilityResponse> QueryAsync(DateTime start, int durationMinutes = 60)
        => _service.GetFloorAvailabilityAsync(_s.Building.Id, _s.Floor.Id, new AvailabilityRequest(start, durationMinutes));

    [Fact]
    public async Task Lista_as_unidades_reservaveis_do_andar_com_a_situacao_no_periodo()
    {
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 60));

        var response = await QueryAsync(Local(3, 10, 30));

        Assert.Equal(_s.Floor.Id, response.FloorId);
        Assert.Equal(Local(3, 10, 30), response.Start);
        Assert.Equal(Local(3, 11, 30), response.End);
        Assert.Equal(
            [
                new ResourceAvailabilityResponse(_s.Desk1.Id, ResourceType.Desk, "DESK-RDAF-00005", "DESK-RDAF-00005", _s.ReadingRoom.Id, "Acervo/Leitura", null, false, UnavailableReason.Reserved),
                new ResourceAvailabilityResponse(_s.Desk2.Id, ResourceType.Desk, "DESK-RDAF-00006", "DESK-RDAF-00006", _s.ReadingRoom.Id, "Acervo/Leitura", null, true),
                new ResourceAvailabilityResponse(_s.Cabin.Id, ResourceType.Room, "ROOM-BCP01S035", "Cabine de estudo", _s.Cabin.Id, "Cabine de estudo", 4, true)
            ],
            response.Resources);
    }

    [Fact]
    public async Task Nao_comparecimento_deixa_o_restante_do_horario_livre()
    {
        var absent = Reservation.ForDesk(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 10), 120));
        absent.Approve(Guid.NewGuid(), Local(3, 9));
        var attended = Reservation.ForDesk(Guid.NewGuid(), _s.Desk2.Id, TimeRange.FromDuration(Local(3, 10), 120));
        attended.Approve(Guid.NewGuid(), Local(3, 9));
        attended.CheckIn(attended.UserId, Local(3, 10, 5), _s.Policy.Attendance, _s.Clock.BusinessTimeZone);
        _s.Reservations.Add(absent);
        _s.Reservations.Add(attended);
        _s.Clock.UtcNow = Local(3, 10, 20);

        var response = await QueryAsync(Local(3, 11));

        Assert.True(response.Resources.Single(r => r.Id == _s.Desk1.Id).Available);
        Assert.False(response.Resources.Single(r => r.Id == _s.Desk2.Id).Available);
    }

    [Fact]
    public async Task Reserva_que_termina_quando_o_periodo_comeca_nao_ocupa_o_recurso()
    {
        _s.AddApproved(Guid.NewGuid(), _s.Desk1.Id, TimeRange.FromDuration(Local(3, 9), 60));

        var response = await QueryAsync(Local(3, 10));

        Assert.True(response.Resources.Single(r => r.Id == _s.Desk1.Id).Available);
    }

    [Theory]
    [InlineData(10, 0, 20, ErrorCodes.ReservationInvalidDuration)]
    [InlineData(10, 0, 150, ErrorCodes.ReservationInvalidDuration)]
    [InlineData(10, 15, 60, ErrorCodes.ReservationSlot)]
    [InlineData(19, 30, 60, ErrorCodes.ReservationOutsideHours)]
    public async Task Periodo_fora_das_regras_e_recusado(int hour, int minute, int duration, string code)
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => QueryAsync(Local(3, hour, minute), duration));

        Assert.Equal(code, ex.Code);
    }

    [Fact]
    public async Task Duracao_nao_positiva_e_erro_de_validacao()
        => await Assert.ThrowsAsync<ValidationException>(() => QueryAsync(Local(3, 10), 0));

    [Fact]
    public async Task Edificio_ou_andar_inexistente_resulta_em_nao_encontrado()
    {
        var request = new AvailabilityRequest(Local(3, 10), 60);

        var building = await Assert.ThrowsAsync<NotFoundException>(() => _service.GetFloorAvailabilityAsync(Guid.NewGuid(), _s.Floor.Id, request));
        var floor = await Assert.ThrowsAsync<NotFoundException>(() => _service.GetFloorAvailabilityAsync(_s.Building.Id, Guid.NewGuid(), request));

        Assert.Equal(ErrorCodes.BuildingNotFound, building.Code);
        Assert.Equal(ErrorCodes.FloorNotFound, floor.Code);
    }

    [Fact]
    public async Task Bloqueio_do_edificio_torna_todo_o_andar_indisponivel()
    {
        _s.AddBlock(BlockTargetType.Building, _s.Building.Id, TimeRange.FromDuration(Local(3, 8), 600));

        var response = await QueryAsync(Local(3, 10));

        Assert.All(response.Resources, r => Assert.Equal((false, UnavailableReason.Blocked), (r.Available, r.Reason)));
    }

    [Fact]
    public async Task Bloqueio_da_sala_atinge_as_mesas_dela_e_nao_as_outras_salas()
    {
        _s.AddBlock(BlockTargetType.Room, _s.ReadingRoom.Id, TimeRange.FromDuration(Local(3, 10), 60));

        var response = await QueryAsync(Local(3, 10));

        Assert.Equal(UnavailableReason.Blocked, response.Resources.Single(r => r.Id == _s.Desk1.Id).Reason);
        Assert.Equal(UnavailableReason.Blocked, response.Resources.Single(r => r.Id == _s.Desk2.Id).Reason);
        Assert.True(response.Resources.Single(r => r.Id == _s.Cabin.Id).Available);
    }

    [Fact]
    public async Task Bloqueio_de_mesa_ou_que_nao_toca_o_periodo_atinge_so_o_que_deve()
    {
        _s.AddBlock(BlockTargetType.Desk, _s.Desk2.Id, TimeRange.FromDuration(Local(3, 10, 30), 30));
        _s.AddBlock(BlockTargetType.Room, _s.Cabin.Id, TimeRange.FromDuration(Local(3, 11), 60));
        var ended = _s.AddBlock(BlockTargetType.Desk, _s.Desk1.Id, TimeRange.FromDuration(Local(3, 8), 600));
        ended.End(Guid.NewGuid(), _s.Clock.UtcNow);

        var response = await QueryAsync(Local(3, 10));

        Assert.Equal(
            [(_s.Desk1.Id, true), (_s.Desk2.Id, false), (_s.Cabin.Id, true)],
            response.Resources.Select(r => (r.Id, r.Available)));
    }
}
