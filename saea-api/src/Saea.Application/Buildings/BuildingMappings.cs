using Mapster;
using Saea.Domain.Buildings.Entities;

namespace Saea.Application.Buildings;

public sealed class BuildingMappings : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<OperatingHours, OperatingHoursResponse>()
            .MapToConstructor(true)
            .Map(dest => dest.DayOfWeek, src => (int)src.DayOfWeek)
            .Map(dest => dest.OpensAt, src => src.OpensAt.ToString("HH:mm"))
            .Map(dest => dest.ClosesAt, src => src.ClosesAt.ToString("HH:mm"));

        config.NewConfig<Room, RoomResourceResponse>()
            .MapToConstructor(true)
            .Map(dest => dest.Desks, src => src.Desks.OrderBy(d => d.ExternalId));

        config.NewConfig<Floor, FloorResourcesResponse>()
            .MapToConstructor(true)
            .Map(dest => dest.FloorId, src => src.Id)
            .Map(dest => dest.Rooms, src => src.Rooms.OrderBy(r => r.ExternalId));
    }
}
