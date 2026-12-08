using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Tests.Buildings;

public class ReservableUnitTests
{
    private static Floor NewFloor() => new Building("BCP", "Biblioteca Central").AddFloor("BCP01", "Pavimento 1", 1);

    [Fact]
    public void Sala_reservavel_aceita_apenas_mesas_nao_reservaveis()
    {
        var cabine = NewFloor().AddRoom("ROOM-BCP01S035", "Cabine de estudo", isReservable: true, capacity: 4);

        cabine.AddDesk("DESK-RDAF-00040", "", isReservable: false);
        var ex = Assert.Throws<BusinessRuleException>(() => cabine.AddDesk("DESK-RDAF-00041", "", isReservable: true));

        Assert.Equal(ErrorCodes.ReservableDeskInReservableRoom, ex.Code);
    }

    [Fact]
    public void Sala_nao_reservavel_aceita_mesas_reservaveis()
    {
        var acervo = NewFloor().AddRoom("ROOM-BCP01S034", "Acervo/Leitura", isReservable: false);

        var desk = acervo.AddDesk("DESK-RDAF-00005", "", isReservable: true);

        Assert.True(desk.IsReservable);
    }

    [Fact]
    public void Sala_com_mesas_reservaveis_nao_pode_se_tornar_reservavel()
    {
        var acervo = NewFloor().AddRoom("ROOM-BCP01S034", "Acervo/Leitura", isReservable: false);
        acervo.AddDesk("DESK-RDAF-00005", "", isReservable: true);

        Assert.Throws<BusinessRuleException>(() => acervo.SetReservable(true));
    }

    [Fact]
    public void Mesa_de_sala_reservavel_nao_pode_se_tornar_reservavel()
    {
        var auditorio = NewFloor().AddRoom("ROOM-BCP02S002", "Auditório", isReservable: true, capacity: 82);
        var poltrona = auditorio.AddDesk("DESK-ADAO-00001", "", isReservable: false);

        Assert.Throws<BusinessRuleException>(() => auditorio.SetDeskReservable(poltrona.Id, true));
        Assert.False(poltrona.IsReservable);
    }

    [Fact]
    public void Sala_pode_virar_reservavel_depois_que_as_mesas_deixam_de_ser()
    {
        var sala = NewFloor().AddRoom("ROOM-BCP02S017", "Periódicos", isReservable: false);
        var mesa = sala.AddDesk("DESK-RDAF-00050", "", isReservable: true);

        sala.SetDeskReservable(mesa.Id, false);
        sala.SetReservable(true);

        Assert.True(sala.IsReservable);
    }
}
