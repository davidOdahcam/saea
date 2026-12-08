using Saea.Domain.Blocks.Entities;
using Saea.Domain.Buildings;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Domain.Tests.Blocks;

public class BlockTests
{
    private static readonly Guid Manager = Guid.NewGuid();
    private static readonly Guid BuildingId = Guid.NewGuid();
    private static readonly Guid RoomId = Guid.NewGuid();
    private static readonly Guid OtherRoomId = Guid.NewGuid();
    private static readonly Guid DeskId = Guid.NewGuid();

    private static DateTime Utc(int day, int hour) => new(2026, 11, day, hour, 0, 0, DateTimeKind.Utc);

    private static Block NewBlock(BlockTargetType type = BlockTargetType.Room, Guid? targetId = null, string reason = "Manutenção do ar-condicionado")
        => Block.For(type, targetId ?? RoomId, new TimeRange(Utc(3, 12), Utc(3, 18)), reason, Manager);

    private static ResourceLocation Room(Guid roomId) => new(roomId, ResourceType.Room, "ROOM-X", "Sala", true, roomId, "Sala", Guid.NewGuid(), "Andar", BuildingId, "BCP", "Biblioteca");

    private static ResourceLocation Desk(Guid deskId, Guid roomId) => new(deskId, ResourceType.Desk, "DESK-X", "Mesa", true, roomId, "Sala", Guid.NewGuid(), "Andar", BuildingId, "BCP", "Biblioteca");

    [Fact]
    public void Bloqueio_guarda_o_alvo_conforme_o_tipo()
    {
        var building = NewBlock(BlockTargetType.Building, BuildingId);
        var desk = NewBlock(BlockTargetType.Desk, DeskId);

        Assert.Equal((BuildingId, (Guid?)null, (Guid?)null), (building.BuildingId!.Value, building.RoomId, building.DeskId));
        Assert.Equal(BuildingId, building.TargetId);
        Assert.Equal(DeskId, desk.DeskId);
        Assert.Equal(DeskId, desk.TargetId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Bloqueio_exige_motivo(string reason)
    {
        var ex = Assert.Throws<BusinessRuleException>(() => NewBlock(reason: reason));
        Assert.Equal(ErrorCodes.BlockInvalidData, ex.Code);
    }

    [Fact]
    public void Motivo_e_aparado_e_limitado_a_500_caracteres()
    {
        Assert.Equal("Inventário", NewBlock(reason: "  Inventário  ").Reason);
        Assert.Throws<BusinessRuleException>(() => NewBlock(reason: new string('a', Block.MaxReasonLength + 1)));
    }

    [Fact]
    public void Bloqueio_de_edificio_atinge_salas_e_mesas_do_edificio()
    {
        var block = NewBlock(BlockTargetType.Building, BuildingId);

        Assert.True(block.Affects(Room(RoomId)));
        Assert.True(block.Affects(Desk(DeskId, OtherRoomId)));
        Assert.False(block.Affects(Room(RoomId) with { BuildingId = Guid.NewGuid() }));
    }

    [Fact]
    public void Bloqueio_de_sala_atinge_a_sala_e_as_mesas_dela()
    {
        var block = NewBlock(BlockTargetType.Room, RoomId);

        Assert.True(block.Affects(Room(RoomId)));
        Assert.True(block.Affects(Desk(DeskId, RoomId)));
        Assert.False(block.Affects(Room(OtherRoomId)));
        Assert.False(block.Affects(Desk(Guid.NewGuid(), OtherRoomId)));
    }

    [Fact]
    public void Bloqueio_de_mesa_atinge_somente_a_mesa()
    {
        var block = NewBlock(BlockTargetType.Desk, DeskId);

        Assert.True(block.Affects(Desk(DeskId, RoomId)));
        Assert.False(block.Affects(Desk(Guid.NewGuid(), RoomId)));
        Assert.False(block.Affects(Room(RoomId)));
    }

    [Theory]
    [InlineData(10, 12, false)]
    [InlineData(18, 19, false)]
    [InlineData(11, 13, true)]
    [InlineData(17, 19, true)]
    [InlineData(13, 14, true)]
    public void Sobreposicao_considera_intervalos_semiabertos(int startHour, int endHour, bool overlaps)
        => Assert.Equal(overlaps, NewBlock().Overlaps(new TimeRange(Utc(3, startHour), Utc(3, endHour))));

    [Fact]
    public void Encerrar_antecipa_o_fim_efetivo()
    {
        var block = NewBlock();

        block.End(Manager, Utc(3, 15));

        Assert.Equal(Utc(3, 15), block.EffectiveEnd);
        Assert.Equal(Manager, block.EndedById);
        Assert.False(block.Overlaps(new TimeRange(Utc(3, 15), Utc(3, 16))));
        Assert.True(block.Overlaps(new TimeRange(Utc(3, 14), Utc(3, 16))));
        Assert.False(block.IsActiveAt(Utc(3, 15)));
    }

    [Fact]
    public void Bloqueio_futuro_encerrado_deixa_de_valer()
    {
        var block = NewBlock();

        block.End(Manager, Utc(2, 10));

        Assert.False(block.Overlaps(new TimeRange(Utc(3, 12), Utc(3, 18))));
        Assert.False(block.IsActiveAt(Utc(2, 10)));
    }

    [Fact]
    public void Bloqueio_ja_terminado_nao_pode_ser_encerrado()
    {
        var block = NewBlock();

        Assert.True(block.IsActiveAt(Utc(3, 17)));
        var ex = Assert.Throws<BusinessRuleException>(() => block.End(Manager, Utc(3, 18)));
        Assert.Equal(ErrorCodes.BlockAlreadyEnded, ex.Code);

        var ended = NewBlock();
        ended.End(Manager, Utc(3, 13));
        Assert.Throws<BusinessRuleException>(() => ended.End(Manager, Utc(3, 14)));
    }
}
