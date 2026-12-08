using Saea.Application.Common.Security;
using Saea.Application.Tests.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Tests.Security;

public class ManagementScopeTests
{
    private static readonly Guid BuildingA = Guid.NewGuid();
    private static readonly Guid BuildingB = Guid.NewGuid();

    private readonly FakeUsers _users = new();

    private Task<ManagementScope> ScopeOfAsync(User user)
    {
        _users.Add(user);
        return new ManagementScopeProvider(new FakeCurrentUser(user.Id), _users).GetAsync();
    }

    [Fact]
    public void Gestor_alcanca_so_o_seu_edificio_e_o_administrador_todos()
    {
        var manager = ManagementScope.ForBuilding(BuildingA);

        Assert.True(manager.Covers(BuildingA));
        Assert.False(manager.Covers(BuildingB));
        Assert.True(ManagementScope.AllBuildings.Covers(BuildingB));
        Assert.Equal(ErrorCodes.BuildingNotManaged, Assert.Throws<ForbiddenException>(() => manager.EnsureCovers(BuildingB)).Code);
    }

    [Fact]
    public async Task Gestor_ativo_atua_no_edificio_gravado_no_banco()
    {
        var scope = await ScopeOfAsync(new User("gestor@saea.ufrrj.br", "Gestora", "hash", UserRole.Manager, BuildingA));

        Assert.Equal(BuildingA, scope.BuildingId);
    }

    [Fact]
    public async Task Administrador_ativo_atua_em_todos_os_edificios()
    {
        var scope = await ScopeOfAsync(new User("admin@saea.ufrrj.br", "Administração", "hash", UserRole.Admin));

        Assert.Same(ManagementScope.AllBuildings, scope);
    }

    [Fact]
    public async Task Troca_de_edificio_vale_na_consulta_seguinte()
    {
        var manager = new User("gestor@saea.ufrrj.br", "Gestora", "hash", UserRole.Manager, BuildingA);
        await ScopeOfAsync(manager);

        manager.ChangeRole(UserRole.Manager, BuildingB);

        Assert.Equal(BuildingB, (await new ManagementScopeProvider(new FakeCurrentUser(manager.Id), _users).GetAsync()).BuildingId);
    }

    [Fact]
    public async Task Conta_inativada_ou_rebaixada_perde_o_acesso_a_gestao()
    {
        var inactive = new User("inativo@saea.ufrrj.br", "Gestor Inativo", "hash", UserRole.Manager, BuildingA);
        inactive.Deactivate();
        var member = new User("membro@saea.ufrrj.br", "Ex-gestor", "hash", UserRole.Member);

        var fromInactive = await Assert.ThrowsAsync<ForbiddenException>(() => ScopeOfAsync(inactive));
        var fromMember = await Assert.ThrowsAsync<ForbiddenException>(() => ScopeOfAsync(member));
        var fromUnknown = await Assert.ThrowsAsync<ForbiddenException>(() => new ManagementScopeProvider(new FakeCurrentUser(Guid.NewGuid()), _users).GetAsync());

        Assert.All([fromInactive, fromMember, fromUnknown], ex => Assert.Equal(ErrorCodes.Forbidden, ex.Code));
    }

    private sealed class FakeUsers : InMemoryRepository<User>, IUserRepository
    {
        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) => Task.FromResult(Items.FirstOrDefault(u => u.Email == normalizedEmail));
        public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default) => Task.FromResult(Items.Any(u => u.Email == normalizedEmail));
        public Task<PagedResult<User>> SearchAsync(UserSearch search, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
