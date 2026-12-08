using System.Linq.Expressions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Saea.Application.Auth;
using Saea.Application.Common.Interfaces;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Repositories;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Tests.Auth;

public class AuthAppServiceTests
{
    private readonly FakeUsers _users = new();
    private readonly AuthAppService _service;

    public AuthAppServiceTests()
    {
        _service = new AuthAppService(_users, new FakeUnitOfWork(), new FakeHasher(), new FakeTokens(), new LoginRequestValidator(), new RegisterRequestValidator(),
            NullLogger<AuthAppService>.Instance);
    }

    [Fact]
    public async Task Credenciais_corretas_devolvem_token_e_dados_do_usuario()
    {
        var user = _users.Add(new User("ana@saea.ufrrj.br", "Ana", "hash:Senha@123", UserRole.Manager, Guid.NewGuid()));

        var response = await _service.LoginAsync(new LoginRequest("  ANA@saea.ufrrj.br ", "Senha@123"));

        Assert.Equal($"token-{user.Id}", response.Token);
        Assert.Equal(new AuthenticatedUser(user.Id, "Ana", "ana@saea.ufrrj.br", UserRole.Manager), response.User);
    }

    [Fact]
    public async Task Senha_errada_e_email_inexistente_recebem_a_mesma_resposta()
    {
        _users.Add(new User("ana@saea.ufrrj.br", "Ana", "hash:Senha@123", UserRole.Member));

        var wrongPassword = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest("ana@saea.ufrrj.br", "errada")));
        var unknownEmail = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest("ninguem@saea.ufrrj.br", "Senha@123")));

        Assert.Equal(ErrorCodes.InvalidCredentials, wrongPassword.Code);
        Assert.Equal(wrongPassword.Code, unknownEmail.Code);
        Assert.Equal(wrongPassword.Message, unknownEmail.Message);
    }

    [Fact]
    public async Task Conta_inativa_nao_autentica()
    {
        var user = new User("ana@saea.ufrrj.br", "Ana", "hash:Senha@123", UserRole.Member);
        user.Deactivate();
        _users.Add(user);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest("ana@saea.ufrrj.br", "Senha@123")));

        Assert.Equal(ErrorCodes.InactiveAccount, ex.Code);
    }

    [Fact]
    public async Task Conta_inativa_com_senha_errada_nao_revela_a_situacao_da_conta()
    {
        var user = new User("ana@saea.ufrrj.br", "Ana", "hash:Senha@123", UserRole.Member);
        user.Deactivate();
        _users.Add(user);

        var ex = await Assert.ThrowsAsync<UnauthorizedException>(() => _service.LoginAsync(new LoginRequest("ana@saea.ufrrj.br", "errada")));

        Assert.Equal(ErrorCodes.InvalidCredentials, ex.Code);
    }

    [Fact]
    public async Task Email_invalido_e_rejeitado_na_validacao()
        => await Assert.ThrowsAsync<ValidationException>(() => _service.LoginAsync(new LoginRequest("nao-e-email", "Senha@123")));

    [Fact]
    public async Task Cadastro_cria_membro_com_senha_protegida_e_ja_autentica()
    {
        var response = await _service.RegisterAsync(new RegisterRequest(" Bruno Lima ", "Bruno@SAEA.UFRRJ.br", "Senha@123"));

        var user = Assert.Single(_users.Items);
        Assert.Equal(UserRole.Member, user.Role);
        Assert.Equal("bruno@saea.ufrrj.br", user.Email);
        Assert.Equal("Bruno Lima", user.FullName);
        Assert.Equal("hash:Senha@123", user.PasswordHash);
        Assert.Equal($"token-{user.Id}", response.Token);
        Assert.Equal(UserRole.Member, response.User.Role);
    }

    [Fact]
    public async Task Cadastro_com_email_ja_usado_e_recusado()
    {
        _users.Add(new User("bruno@saea.ufrrj.br", "Bruno", "hash:x", UserRole.Member));

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _service.RegisterAsync(new RegisterRequest("Outro Bruno", "BRUNO@saea.ufrrj.br", "Senha@123")));

        Assert.Equal(ErrorCodes.EmailInUse, ex.Code);
    }

    [Theory]
    [InlineData("Bruno Lima", "bruno@saea.ufrrj.br", "curta1")]
    [InlineData("Bo", "bruno@saea.ufrrj.br", "Senha@123")]
    [InlineData("Bruno Lima", "bruno", "Senha@123")]
    public async Task Cadastro_com_dados_invalidos_e_rejeitado(string nome, string email, string senha)
        => await Assert.ThrowsAsync<ValidationException>(() => _service.RegisterAsync(new RegisterRequest(nome, email, senha)));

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

    private sealed class FakeTokens : IJwtTokenService
    {
        public AccessToken Generate(User user) => new($"token-{user.Id}", DateTime.UtcNow.AddHours(8));
    }

    private sealed class FakeUsers : IUserRepository
    {
        private readonly List<User> _items = [];

        public IReadOnlyList<User> Items => _items;

        public User Add(User user)
        {
            _items.Add(user);
            return user;
        }

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default)
            => Task.FromResult(_items.FirstOrDefault(u => u.Email == normalizedEmail));

        public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default)
            => Task.FromResult(_items.Any(u => u.Email == normalizedEmail));

        public Task<PagedResult<User>> SearchAsync(UserSearch search, CancellationToken ct = default)
            => throw new NotSupportedException("A busca de usuários é coberta pelos testes de integração.");

        public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.FirstOrDefault(u => u.Id == id));
        public Task<bool> AnyAsync(Expression<Func<User, bool>> predicate, CancellationToken ct = default) => Task.FromResult(_items.AsQueryable().Any(predicate));
        void Domain.Repositories.IRepository<User>.Add(User entity) => _items.Add(entity);
        public void Update(User entity) { }
        public void Remove(User entity) => _items.Remove(entity);
    }
}
