using Saea.Application.Common.Interfaces;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Common.Security;

/// <summary><see cref="BuildingId"/> nulo: o administrador, que atua em todos os edifícios.</summary>
public sealed record ManagementScope(Guid? BuildingId)
{
    public static readonly ManagementScope AllBuildings = new((Guid?)null);

    public static ManagementScope ForBuilding(Guid buildingId) => new(buildingId);

    public bool Covers(Guid buildingId) => BuildingId is null || BuildingId == buildingId;

    public void EnsureCovers(Guid buildingId)
    {
        if (!Covers(buildingId))
            throw new ForbiddenException(ErrorCodes.BuildingNotManaged, "Você só pode atuar no edifício que gerencia.");
    }
}

public interface IManagementScopeProvider
{
    /// <summary>
    /// Lê o papel, a situação e o edifício do banco, e não do token, para que uma mudança feita pelo
    /// administrador valha já na operação seguinte.
    /// </summary>
    Task<ManagementScope> GetAsync(CancellationToken ct = default);
}

public sealed class ManagementScopeProvider(ICurrentUserService currentUser, IUserRepository users) : IManagementScopeProvider
{
    public async Task<ManagementScope> GetAsync(CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(currentUser.RequireUserId(), ct);
        return user switch
        {
            { IsActive: true, Role: UserRole.Admin } => ManagementScope.AllBuildings,
            { IsActive: true, Role: UserRole.Manager, BuildingId: { } buildingId } => ManagementScope.ForBuilding(buildingId),
            _ => throw new ForbiddenException(ErrorCodes.Forbidden, "Seu acesso à gestão mudou. Saia e entre de novo no sistema.")
        };
    }
}
