using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common.Exceptions;

namespace Saea.Domain.Tests.Buildings;

public class BuildingTests
{
    [Fact]
    public void Novo_edificio_tem_codigo_em_maiusculas_e_politica_padrao()
    {
        var building = new Building(" bcp ", " Biblioteca Central ");

        Assert.Equal("BCP", building.Code);
        Assert.Equal("Biblioteca Central", building.Name);
        Assert.Equal(5, building.MinAdvanceMinutes);
        Assert.Equal(30, building.MaxAdvanceDays);
        Assert.Equal(30, building.SlotMinutes);
    }

    [Theory]
    [InlineData(-1, 30, 30)]
    [InlineData(5, 0, 30)]
    [InlineData(5, 30, 0)]
    [InlineData(5, 30, 50)]
    [InlineData(5, 30, 480)]
    public void Politica_invalida_viola_regra(int minAdvance, int maxDays, int slot)
    {
        var building = new Building("BCP", "Biblioteca Central");

        Assert.Throws<BusinessRuleException>(() => building.UpdatePolicy(minAdvance, maxDays, slot));
    }

    [Fact]
    public void Horario_de_funcionamento_e_definido_por_dia_e_pode_ser_substituido()
    {
        var building = new Building("BCP", "Biblioteca Central");

        building.SetOperatingHours(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(20, 0));
        building.SetOperatingHours(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(18, 0));

        var monday = Assert.Single(building.OperatingHours);
        Assert.Equal(new TimeOnly(9, 0), monday.OpensAt);
        Assert.Equal(new TimeOnly(18, 0), monday.ClosesAt);
    }

    [Fact]
    public void Dia_sem_horario_ou_fechado_nao_tem_funcionamento()
    {
        var building = new Building("BCP", "Biblioteca Central");
        building.SetOperatingHours(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(17, 0)).MarkClosed();

        Assert.Null(building.HoursOn(DayOfWeek.Sunday));
        Assert.Null(building.HoursOn(DayOfWeek.Saturday));
    }

    [Fact]
    public void Fechamento_antes_da_abertura_viola_regra()
    {
        var building = new Building("BCP", "Biblioteca Central");

        Assert.Throws<BusinessRuleException>(() => building.SetOperatingHours(DayOfWeek.Monday, new TimeOnly(20, 0), new TimeOnly(8, 0)));
    }
}
