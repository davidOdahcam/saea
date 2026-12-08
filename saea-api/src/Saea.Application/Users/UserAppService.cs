using FluentValidation;
using Microsoft.Extensions.Logging;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Logging;
using Saea.Domain.Buildings.Repositories;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Users;

public interface IUserAppService
{
    Task<PagedResponse<UserResponse>> ListAsync(UserListQuery query, CancellationToken ct = default);
    Task<UserResponse> GetAsync(Guid userId, CancellationToken ct = default);
    Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<UserResponse> UpdateAsync(Guid userId, UpdateUserRequest request, CancellationToken ct = default);
    Task<UserResponse> ActivateAsync(Guid userId, CancellationToken ct = default);
    Task<UserResponse> DeactivateAsync(Guid userId, CancellationToken ct = default);
    Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, CancellationToken ct = default);
}

public sealed class UserAppService(
    IUserRepository users,
    IBuildingRepository buildings,
    IUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    ICurrentUserService currentUser,
    IValidator<UserListQuery> listValidator,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<ResetPasswordRequest> passwordValidator,
    ILogger<UserAppService> logger) : IUserAppService
{
    public async Task<PagedResponse<UserResponse>> ListAsync(UserListQuery query, CancellationToken ct = default)
    {
        await listValidator.ValidateAndThrowAsync(query, ct);
        var page = await users.SearchAsync(new UserSearch(query.Q, query.Role, query.Active, query.Page, query.PageSize), ct);
        return new PagedResponse<UserResponse>(page.Items.Select(ToResponse).ToList(), page.Total, page.Page, page.PageSize);
    }

    public async Task<UserResponse> GetAsync(Guid userId, CancellationToken ct = default)
        => ToResponse(await FindAsync(userId, ct));

    public async Task<UserResponse> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        await createValidator.ValidateAndThrowAsync(request, ct);

        var email = User.NormalizeEmail(request.Email);
        if (await users.ExistsByEmailAsync(email, ct))
            throw new ConflictException(ErrorCodes.EmailInUse, "Já existe uma conta com este e-mail.");
        await EnsureBuildingExistsAsync(request.BuildingId, ct);

        var user = new User(email, request.FullName, hasher.Hash(request.Password), request.Role, request.BuildingId);
        users.Add(user);
        await unitOfWork.SaveChangesAsync(ct);
        logger.UserCreated(user.Id, user.Role, currentUser.RequireUserId());
        return ToResponse(user);
    }

    public async Task<UserResponse> UpdateAsync(Guid userId, UpdateUserRequest request, CancellationToken ct = default)
    {
        await updateValidator.ValidateAndThrowAsync(request, ct);
        var user = await FindAsync(userId, ct);
        if (userId == currentUser.RequireUserId() && request.Role != UserRole.Admin)
            throw new BusinessRuleException(ErrorCodes.UserSelfProtection, "Você não pode rebaixar o seu próprio papel. Peça a outro administrador.");
        await EnsureBuildingExistsAsync(request.BuildingId, ct);

        user.UpdateFullName(request.FullName);
        if (user.Role != request.Role || user.BuildingId != request.BuildingId)
            user.ChangeRole(request.Role, request.BuildingId);
        await unitOfWork.SaveChangesAsync(ct);
        logger.UserUpdated(user.Id, user.Role, currentUser.RequireUserId());
        return ToResponse(user);
    }

    public async Task<UserResponse> ActivateAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await FindAsync(userId, ct);
        if (!user.IsActive)
        {
            user.Activate();
            await unitOfWork.SaveChangesAsync(ct);
            logger.UserActivated(user.Id, currentUser.RequireUserId());
        }
        return ToResponse(user);
    }

    public async Task<UserResponse> DeactivateAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await FindAsync(userId, ct);
        if (userId == currentUser.RequireUserId())
            throw new BusinessRuleException(ErrorCodes.UserSelfProtection, "Você não pode inativar a sua própria conta.");

        if (user.IsActive)
        {
            user.Deactivate();
            await unitOfWork.SaveChangesAsync(ct);
            logger.UserDeactivated(user.Id, currentUser.RequireUserId());
        }
        return ToResponse(user);
    }

    public async Task ResetPasswordAsync(Guid userId, ResetPasswordRequest request, CancellationToken ct = default)
    {
        await passwordValidator.ValidateAndThrowAsync(request, ct);
        var user = await FindAsync(userId, ct);
        user.ChangePassword(hasher.Hash(request.Password));
        await unitOfWork.SaveChangesAsync(ct);
        logger.UserPasswordReset(user.Id, currentUser.RequireUserId());
    }

    private async Task<User> FindAsync(Guid userId, CancellationToken ct)
        => await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException(ErrorCodes.UserNotFound, "Usuário não encontrado.");

    private async Task EnsureBuildingExistsAsync(Guid? buildingId, CancellationToken ct)
    {
        if (buildingId is { } id && !await buildings.AnyAsync(b => b.Id == id, ct))
            throw new NotFoundException(ErrorCodes.BuildingNotFound, "Edifício não encontrado.");
    }

    private static UserResponse ToResponse(User user)
        => new(user.Id, user.FullName, user.Email, user.Role, user.BuildingId, user.IsActive, user.CreatedAt, user.UpdatedAt);
}
