using FluentValidation;
using Saea.Application.Common.Validation;
using Saea.Domain.Users.Entities;

namespace Saea.Application.Auth;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithName("E-mail");
        RuleFor(x => x.Password).NotEmpty().WithName("Senha");
    }
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName).ValidFullName();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).ValidPassword();
    }
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator() => RuleFor(x => x.Email).ValidEmail();
}

public sealed class NewPasswordRequestValidator : AbstractValidator<NewPasswordRequest>
{
    public NewPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(PasswordResetToken.MaxTokenLength).WithName("Link de recuperação");
        RuleFor(x => x.Password).ValidPassword();
    }
}
