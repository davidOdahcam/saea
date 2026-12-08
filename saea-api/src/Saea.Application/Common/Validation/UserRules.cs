using FluentValidation;

namespace Saea.Application.Common.Validation;

public static class UserRules
{
    public const int FullNameMinLength = 3;
    public const int FullNameMaxLength = 120;
    public const int EmailMaxLength = 180;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 100;

    public static IRuleBuilderOptions<T, string> ValidFullName<T>(this IRuleBuilder<T, string> rule)
        => rule.NotEmpty().MinimumLength(FullNameMinLength).MaximumLength(FullNameMaxLength).WithName("Nome completo");

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule)
        => rule.NotEmpty().EmailAddress().MaximumLength(EmailMaxLength).WithName("E-mail");

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule)
        => rule.NotEmpty().MinimumLength(PasswordMinLength).MaximumLength(PasswordMaxLength).WithName("Senha");
}
