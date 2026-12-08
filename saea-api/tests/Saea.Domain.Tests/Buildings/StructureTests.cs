using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Tests.Buildings;

public class StructureTests
{
    private static Floor NewFloor() => new Building("BCP", "Biblioteca Central").AddFloor("bcp01", "Pavimento 1", 1, "bcp01");

    [Fact]
    public void Hierarquia_liga_cada_nivel_ao_seu_pai()
    {
        var building = new Building("BCP", "Biblioteca Central");
        var floor = building.AddFloor("bcp01", "Pavimento 1", 1, "bcp01");
        var room = floor.AddRoom("ROOM-BCP01S034", "Acervo/Leitura", isReservable: false, capacity: 150);
        var desk = room.AddDesk("DESK-RDAF-00005", "", isReservable: true);

        Assert.Equal(building.Id, floor.BuildingId);
        Assert.Equal("BCP01", floor.Code);
        Assert.Equal(floor.Id, room.FloorId);
        Assert.Equal(150, room.Capacity);
        Assert.Equal(room.Id, desk.RoomId);
        Assert.Same(desk, Assert.Single(room.Desks));
    }

    [Fact]
    public void Codigo_de_andar_e_unico_no_edificio()
    {
        var building = new Building("BCP", "Biblioteca Central");
        building.AddFloor("BCP01", "Pavimento 1", 1);

        Assert.Throws<BusinessRuleException>(() => building.AddFloor("bcp01", "Outro", 2));
    }

    [Fact]
    public void Identificadores_externos_sao_normalizados_em_maiusculas()
    {
        var room = NewFloor().AddRoom(" room-bcp01s035 ", "Cabine de estudo", isReservable: true, capacity: 4);

        Assert.Equal("ROOM-BCP01S035", room.ExternalId);
    }

    [Fact]
    public void Mesa_sem_nome_e_exibida_pelo_identificador()
    {
        var desk = NewFloor().AddRoom("ROOM-BCP01S018", "E-books", false).AddDesk("desk-rtbo-00012", " ", true);

        Assert.Equal("DESK-RTBO-00012", desk.Name);
    }

    [Theory]
    [InlineData("BCP01S035")]
    [InlineData("DESK-00001")]
    [InlineData("ROOM-")]
    public void Sala_exige_prefixo_ROOM(string externalId)
        => Assert.Throws<BusinessRuleException>(() => NewFloor().AddRoom(externalId, "Sala", false));

    [Fact]
    public void Mesa_exige_prefixo_DESK()
        => Assert.Throws<BusinessRuleException>(() => NewFloor().AddRoom("ROOM-BCP01S018", "E-books", false).AddDesk("ROOM-X", "", true));

    [Fact]
    public void Capacidade_negativa_viola_regra()
        => Assert.Throws<BusinessRuleException>(() => NewFloor().AddRoom("ROOM-BCP01S001", "Hall", false, capacity: -1));

    [Fact]
    public void Salas_e_mesas_recebem_codigos_de_check_in_distintos()
    {
        var room = NewFloor().AddRoom("ROOM-BCP01S018", "E-books", false);
        var desk = room.AddDesk("DESK-RTBO-00012", "", true);
        var other = room.AddDesk("DESK-RTBO-00013", "", true);
        string[] codes = [room.CheckInCode, desk.CheckInCode, other.CheckInCode];

        Assert.All(codes, code => Assert.Matches("^[0-9a-f]{32}$", code));
        Assert.Equal(3, codes.Distinct().Count());
    }
}
