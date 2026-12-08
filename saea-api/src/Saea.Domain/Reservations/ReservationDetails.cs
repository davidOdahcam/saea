using Saea.Domain.Buildings;
using Saea.Domain.Reservations.Entities;

namespace Saea.Domain.Reservations;

public sealed record ReservationDetails(Reservation Reservation, ResourceLocation Resource, string UserName, string UserEmail);
