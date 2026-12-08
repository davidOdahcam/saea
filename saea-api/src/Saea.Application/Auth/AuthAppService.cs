using FluentValidation;
using Mapster;
using Microsoft.Extensions.Logging;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Auth;

public interface IAuthAppService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
}

public sealed class AuthAppService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    IJwtTokenService tokens,
    IValidator<LoginRequest> loginValidator,
    IValidator<RegisterRequest> registerValidator,
    ILogger<AuthAppService> logger) : IAuthAppService
{
    private const string DummyHash = "v1.100000.hctXZilMkaB+7IGobIdoCg==.j6JnXN27G8Pj8rvDjfqubo/KSsj7lVRjhPwSCUuULnw=";

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), ct);
        var passwordMatches = hasher.Verify(request.Password, user?.PasswordHash ?? DummyHash);

        if (user is null || !passwordMatches)
            throw new UnauthorizedException(ErrorCodes.InvalidCredentials, "E-mail ou senha incorretos.");

        if (!user.IsActive)
            throw new UnauthorizedException(ErrorCodes.InactiveAccount, "Sua conta está inativa. Procure a administração da biblioteca.");

        return CreateSession(user);
    }

    public async Task<LoginResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        if (await users.ExistsByEmailAsync(email, ct))
            throw new ConflictException(ErrorCodes.EmailInUse, "Já existe uma conta com este e-mail.");

        var user = new User(email, request.FullName, hasher.Hash(request.Password), UserRole.Member);
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);
        logger.UserRegistered(user.Id, user.Role);

        return CreateSession(user);
    }

    private LoginResponse CreateSession(User user)
    {
        var token = tokens.Generate(user);
        return new LoginResponse(token.Token, token.ExpiresAtUtc, user.Adapt<AuthenticatedUser>());
    }
}
