using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;

namespace Saea.Domain.Users.Entities;

public class User : Entity
{
    public string Email { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public UserRole Role { get; private set; }
    public bool IsActive { get; private set; } = true;

    /// <summary>Edifício em que o gestor atua; null para o membro e o administrador.</summary>
    public Guid? BuildingId { get; private set; }

    private User() { }

    public User(string email, string fullName, string passwordHash, UserRole role, Guid? buildingId = null)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new BusinessRuleException(ErrorCodes.UserInvalidData, "O e-mail é obrigatório.");

        Email = NormalizeEmail(email);
        SetFullName(fullName);
        SetPasswordHash(passwordHash);
        SetRole(role, buildingId);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void UpdateFullName(string fullName)
    {
        SetFullName(fullName);
        Touch();
    }

    public void ChangeRole(UserRole role, Guid? buildingId = null)
    {
        SetRole(role, buildingId);
        Touch();
    }

    public void ChangePassword(string passwordHash)
    {
        SetPasswordHash(passwordHash);
        Touch();
    }

    public void Activate()
    {
        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }

    private void SetFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new BusinessRuleException(ErrorCodes.UserInvalidData, "O nome é obrigatório.");
        FullName = fullName.Trim();
    }

    private void SetRole(UserRole role, Guid? buildingId)
    {
        if (role == UserRole.Manager && (buildingId is null || buildingId == Guid.Empty))
            throw new BusinessRuleException(ErrorCodes.UserInvalidData, "Informe o edifício em que o gestor vai atuar.");
        if (role != UserRole.Manager && buildingId is not null)
            throw new BusinessRuleException(ErrorCodes.UserInvalidData, "Só o gestor é vinculado a um edifício.");

        Role = role;
        BuildingId = buildingId;
    }

    private void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new BusinessRuleException(ErrorCodes.UserInvalidData, "A senha é obrigatória.");
        PasswordHash = passwordHash;
    }
}
