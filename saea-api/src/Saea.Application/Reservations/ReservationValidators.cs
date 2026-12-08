using FluentValidation;
using Saea.Domain.Reservations.Entities;

namespace Saea.Application.Reservations;

public sealed class AvailabilityRequestValidator : AbstractValidator<AvailabilityRequest>
{
    public AvailabilityRequestValidator()
    {
        RuleFor(x => x.Start).NotEmpty().WithName("Início");
        RuleFor(x => x.DurationMinutes).GreaterThan(0).WithName("Duração");
    }
}

public sealed class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequest>
{
    public CreateReservationRequestValidator()
    {
        RuleFor(x => x.ResourceType).IsInEnum().WithName("Tipo do recurso");
        RuleFor(x => x.ResourceId).NotEmpty().WithName("Recurso");
        RuleFor(x => x.Start).NotEmpty().WithName("Início");
        RuleFor(x => x.DurationMinutes).GreaterThan(0).WithName("Duração");
        RuleFor(x => x.Notes).MaximumLength(Reservation.MaxNotesLength).WithName("Observações");
    }
}

public sealed class DecisionRequestValidator : AbstractValidator<DecisionRequest>
{
    public DecisionRequestValidator()
    {
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason)).WithMessage("Informe o motivo.")
            .MaximumLength(Reservation.MaxReasonLength).WithName("Motivo");
    }
}

public sealed class ApprovedReservationsQueryValidator : AbstractValidator<ApprovedReservationsQuery>
{
    public ApprovedReservationsQueryValidator()
    {
        RuleFor(x => x.To)
            .Must((query, to) => query.From is null || to is null || to > query.From)
            .WithMessage("O fim do período deve ser posterior ao início.");
    }
}

public sealed class CheckInRequestValidator : AbstractValidator<CheckInRequest>
{
    public CheckInRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64).WithName("Código");
    }
}
