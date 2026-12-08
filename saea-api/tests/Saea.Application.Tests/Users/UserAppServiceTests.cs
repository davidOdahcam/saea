using System.Linq.Expressions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Saea.Application.Common.Interfaces;
using Saea.Application.Tests.Reservations;
using Saea.Application.Users;
using Saea.Domain.Buildings.Entities;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Tests.Users;

public class UserAppServiceTests
{
    private readonly FakeUsers _users = new();
    private readonly FakeBuildingRepository _buildings = new();
    private readonly Building _library = new("BCP", "Biblioteca Central");
    private readonly Building _annex = new("ANX", "Anexo");
    private readonly User _admin = new("admin@saea.ufrrj.br", "Administração", "hash:Admin@123", UserRole.Admin);
    private readonly UserAppService _service;

    public UserAppServiceTests()
    {
        _users.Add(_admin);
        _buildings.Add(_library);
        _buildings.Add(_annex);
        _service = new UserAppService(_users, _buildings, new FakeUnitOfWork(), new FakeHasher(), new FakeCurrentUser(_admin.Id),
            new UserListQueryValidator(), new CreateUserRequestValidator(), new UpdateUserRequestValidator(), new ResetPasswordRequestValidator(),
            NullLogger<UserAppService>.Instance);
    }

    [Fact]
    public async Task Cadastro_normaliza_o_email_e_guarda_so_o_hash_da_senha()
    {
        var created = await _service.CreateAsync(new CreateUserRequest("Carla Dias", "  CARLA@SAEA.UFRRJ.br ", "Senha@123", UserRole.Manager, _library.Id));

        var saved = Assert.Single(_users.Items, u => u.Id == created.Id);
        Assert.Equal("carla@saea.ufrrj.br", saved.Email);
        Assert.Equal("hash:Senha@123", saved.PasswordHash);
        Assert.Equal((UserRole.Manager, _library.Id), (saved.Role, saved.BuildingId));
        Assert.Equal(_library.Id, created.BuildingId);
    }

    [Fact]
    public async Task Gestor_precisa_do_edificio_e_so_ele_tem_um()
    {
        await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(new CreateUserRequest("Carla Dias", "carla@saea.ufrrj.br", "Senha@123", UserRole.Manager)));
        await Assert.ThrowsAsync<ValidationException>(() => _service.CreateAsync(new CreateUserRequest("Bruno Lima", "bruno@saea.ufrrj.br", "Senha@123", UserRole.Member, _library.Id)));

        Assert.Equal([_admin], _users.Items);
    }

    [Fact]
    public async Task Edificio_inexistente_resulta_em_nao_encontrado()
    {
        var ex = await Assert.ThrowsAsync<NotFoundException>(() => _service.CreateAsync(new CreateUserRequest("Carla Dias", "carla@saea.ufrrj.br", "Senha@123", UserRole.Manager, Guid.NewGuid())));

        Assert.Equal(ErrorCodes.BuildingNotFound, ex.Code);
    }

    [Fact]
    public async Task Administrador_troca_o_edificio_do_gestor_e_o_vinculo_some_quando_ele_deixa_de_ser_gestor()
    {
        var manager = _users.Add(new User("carla@saea.ufrrj.br", "Carla Dias", "hash:x", UserRole.Manager, _library.Id));

        var moved = await _service.UpdateAsync(manager.Id, new UpdateUserRequest("Carla Dias", UserRole.Manager, _annex.Id));
        Assert.Equal(_annex.Id, moved.BuildingId);

        var demoted = await _service.UpdateAsync(manager.Id, new UpdateUserRequest("Carla Dias", UserRole.Member));
        Assert.Equal((UserRole.Member, (Guid?)null), (demoted.Role, demoted.BuildingId));
        Assert.Equal((UserRole.Member, (Guid?)null), (manager.Role, manager.BuildingId));
    }

    [Fact]
    public async Task Email_repetido_e_conflito_mesmo_com_maiusculas()
    {
        var ex = await Assert.ThrowsAsync<ConflictException>(() => _service.CreateAsync(new CreateUserRequest("Outra", "ADMIN@saea.ufrrj.br", "Senha@123", UserRole.Member)));

        Assert.Equal(ErrorCodes.EmailInUse, ex.Code);
    }

    [Fact]
    public async Task Administrador_nao_rebaixa_nem_inativa_a_si_mesmo()
    {
        var demote = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.UpdateAsync(_admin.Id, new UpdateUserRequest("Administração", UserRole.Member)));
        var deactivate = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.DeactivateAsync(_admin.Id));

        Assert.Equal(ErrorCodes.UserSelfProtection, demote.Code);
        Assert.Equal(ErrorCodes.UserSelfProtection, deactivate.Code);
        Assert.Equal((UserRole.Admin, true), (_admin.Role, _admin.IsActive));
    }

    [Fact]
    public async Task Administrador_promove_rebaixa_e_inativa_outras_pessoas()
    {
        var other = _users.Add(new User("ana@saea.ufrrj.br", "Ana Souza", "hash:x", UserRole.Admin));

        await _service.UpdateAsync(other.Id, new UpdateUserRequest("Ana Souza", UserRole.Manager, _library.Id));
        await _service.DeactivateAsync(other.Id);

        Assert.Equal((UserRole.Manager, _library.Id, false), (other.Role, other.BuildingId, other.IsActive));
    }

    [Fact]
    public async Task Redefinir_senha_troca_o_hash()
    {
        var other = _users.Add(new User("ana@saea.ufrrj.br", "Ana Souza", "hash:antiga", UserRole.Member));

        await _service.ResetPasswordAsync(other.Id, new ResetPasswordRequest("NovaSenha@2026"));

        Assert.Equal("hash:NovaSenha@2026", other.PasswordHash);
    }

    [Fact]
    public async Task Senha_curta_e_erro_de_validacao()
        => await Assert.ThrowsAsync<ValidationException>(() => _service.ResetPasswordAsync(_admin.Id, new ResetPasswordRequest("curta")));

    private sealed class FakeUsers : IUserRepository
    {
        private readonly List<User> _items = [];

        public IReadOnlyList<User> Items => _items;

        public User Add(User user)
        {
            _items.Add(user);
            return user;
        }

        void IRepository<User>.Add(User entity) => _items.Add(entity);
        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default) => Task.FromResult(_items.FirstOrDefault(u => u.Email == normalizedEmail));
        public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default) => Task.FromResult(_items.Any(u => u.Email == normalizedEmail));
        public Task<PagedResult<User>> SearchAsync(UserSearch search, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.FirstOrDefault(u => u.Id == id));
        public Task<bool> AnyAsync(Expression<Func<User, bool>> predicate, CancellationToken ct = default) => Task.FromResult(_items.AsQueryable().Any(predicate));
        public void Update(User entity) { }
        public void Remove(User entity) => _items.Remove(entity);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
        public Task<T> ExecuteInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct = default) => operation(ct);
        public Task AcquireLockAsync(string name, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hash:{password}";
        public bool Verify(string password, string hash) => hash == $"hash:{password}";
    }

    private sealed class FakeCurrentUser(Guid userId) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public UserRole? Role => UserRole.Admin;
        public bool IsAuthenticated => true;
    }
}
