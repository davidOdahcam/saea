using FluentValidation;
using Saea.Application.Common.Validation;
using Saea.Domain.Enums;

namespace Saea.Application.Users;

public sealed class UserListQueryValidator : AbstractValidator<UserListQuery>
{
    public const int MaxPageSize = 100;

    public UserListQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(UserRules.EmailMaxLength).WithName("Busca");
        RuleFor(x => x.Role).IsInEnum().WithName("Papel");
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithName("Página");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithName("Itens por página");
    }
}

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).ValidPassword();
        RuleFor(x => x.Role).IsInEnum().WithName("Papel");
        RuleFor(x => x.BuildingId).NotEmpty().WithMessage(ManagerBuilding.Required).When(x => x.Role == UserRole.Manager);
        RuleFor(x => x.BuildingId).Null().WithMessage(ManagerBuilding.OnlyManagers).When(x => x.Role != UserRole.Manager);
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Role).IsInEnum().WithName("Papel");
        RuleFor(x => x.BuildingId).NotEmpty().WithMessage(ManagerBuilding.Required).When(x => x.Role == UserRole.Manager);
        RuleFor(x => x.BuildingId).Null().WithMessage(ManagerBuilding.OnlyManagers).When(x => x.Role != UserRole.Manager);
    }
}

internal static class ManagerBuilding
{
    public const string Required = "Escolha o edifício em que o gestor vai atuar.";
    public const string OnlyManagers = "Só o gestor é vinculado a um edifício.";
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Password).ValidPassword();
    }
}
