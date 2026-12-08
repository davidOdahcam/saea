using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Users.Entities;

namespace Saea.Domain.Tests.Users;

public class UserTests
{
    [Fact]
    public void Novo_usuario_tem_email_normalizado_e_comeca_ativo()
    {
        var user = new User("  Maria.Silva@SAEA.UFRRJ.br ", " Maria Silva ", "hash", UserRole.Member);

        Assert.Equal("maria.silva@saea.ufrrj.br", user.Email);
        Assert.Equal("Maria Silva", user.FullName);
        Assert.True(user.IsActive);
    }

    [Theory]
    [InlineData("", "Maria", "hash")]
    [InlineData("maria@saea.ufrrj.br", " ", "hash")]
    [InlineData("maria@saea.ufrrj.br", "Maria", "")]
    public void Dados_obrigatorios_ausentes_violam_regra(string email, string nome, string hash)
    {
        var ex = Assert.Throws<BusinessRuleException>(() => new User(email, nome, hash, UserRole.Member));

        Assert.Equal(ErrorCodes.UserInvalidData, ex.Code);
    }

    [Fact]
    public void Gestor_e_vinculado_ao_edificio_em_que_atua()
    {
        var buildingId = Guid.NewGuid();

        var manager = new User("gestor@saea.ufrrj.br", "Gestora", "hash", UserRole.Manager, buildingId);

        Assert.Equal((UserRole.Manager, buildingId), (manager.Role, manager.BuildingId));
        Assert.Null(new User("admin@saea.ufrrj.br", "Administração", "hash", UserRole.Admin).BuildingId);
    }

    [Fact]
    public void Gestor_sem_edificio_e_outro_papel_com_edificio_violam_regra()
    {
        var withoutBuilding = Assert.Throws<BusinessRuleException>(() => new User("gestor@saea.ufrrj.br", "Gestora", "hash", UserRole.Manager));
        var emptyBuilding = Assert.Throws<BusinessRuleException>(() => new User("gestor@saea.ufrrj.br", "Gestora", "hash", UserRole.Manager, Guid.Empty));
        var memberWithBuilding = Assert.Throws<BusinessRuleException>(() => new User("maria@saea.ufrrj.br", "Maria", "hash", UserRole.Member, Guid.NewGuid()));
        var adminWithBuilding = Assert.Throws<BusinessRuleException>(() => new User("admin@saea.ufrrj.br", "Administração", "hash", UserRole.Admin, Guid.NewGuid()));

        Assert.All([withoutBuilding, emptyBuilding, memberWithBuilding, adminWithBuilding], ex => Assert.Equal(ErrorCodes.UserInvalidData, ex.Code));
    }

    [Fact]
    public void Trocar_o_papel_leva_ou_tira_o_edificio()
    {
        var user = new User("maria@saea.ufrrj.br", "Maria", "hash", UserRole.Member);
        var buildingId = Guid.NewGuid();

        Assert.Throws<BusinessRuleException>(() => user.ChangeRole(UserRole.Manager));
        Assert.Equal((UserRole.Member, (Guid?)null), (user.Role, user.BuildingId));

        user.ChangeRole(UserRole.Manager, buildingId);
        Assert.Equal((UserRole.Manager, buildingId), (user.Role, user.BuildingId));
        Assert.NotNull(user.UpdatedAt);

        user.ChangeRole(UserRole.Admin);
        Assert.Equal((UserRole.Admin, (Guid?)null), (user.Role, user.BuildingId));
    }

    [Fact]
    public void Desativar_e_reativar_registram_a_alteracao()
    {
        var user = new User("maria@saea.ufrrj.br", "Maria", "hash", UserRole.Member);

        user.Deactivate();
        Assert.False(user.IsActive);
        Assert.NotNull(user.UpdatedAt);

        user.Activate();
        Assert.True(user.IsActive);
    }
}
