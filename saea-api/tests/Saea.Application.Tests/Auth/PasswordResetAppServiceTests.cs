using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.Extensions.Options;
using Saea.Application.Auth;
using Saea.Application.Common.Interfaces;
using Saea.Application.Common.Settings;
using Saea.Application.Tests.Reservations;
using Saea.Domain.Common;
using Saea.Domain.Common.Exceptions;
using Saea.Domain.Enums;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Domain.Users.Repositories;

namespace Saea.Application.Tests.Auth;

/// <summary>Relógio parado no sábado, 7/11/2026, 12:00 em Brasília.</summary>
public partial class PasswordResetAppServiceTests
{
    private static readonly DateTime Now = new(2026, 11, 7, 15, 0, 0, DateTimeKind.Utc);

    private readonly FixedClock _clock = new(Now);
    private readonly FakeUsers _users = new();
    private readonly FakeResetTokens _tokens = new();
    private readonly FakeNotificationRepository _notifications = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly EmailSettings _email = new() { Enabled = true, SiteUrl = "https://saea.exemplo.br/" };
    private readonly ListLogger<PasswordResetAppService> _log = new();
    private readonly PasswordResetAppService _service;
    private readonly User _ana;

    public PasswordResetAppServiceTests()
    {
        _service = new PasswordResetAppService(_users, _tokens, _notifications, _unitOfWork, new FakeHasher(), _clock, Options.Create(_email),
            new ForgotPasswordRequestValidator(), new NewPasswordRequestValidator(), _log);
        _ana = _users.AddUser(new User("ana@saea.ufrrj.br", "Ana Lima", "hash:Antiga@123", UserRole.Member));
    }

    [GeneratedRegex("#token=([A-Za-z0-9_-]+)")]
    private static partial Regex TokenInLink();

    private string TokenSentTo(int index = 0) => TokenInLink().Match(_notifications.Items[index].Body).Groups[1].Value;

    [Fact]
    public async Task Pedido_de_conta_ativa_registra_o_link_e_o_email_com_ele()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("  ANA@saea.ufrrj.br "));

        var reset = Assert.Single(_tokens.Items);
        Assert.Equal((_ana.Id, Now.AddMinutes(30)), (reset.UserId, reset.ExpiresAt));
        var email = Assert.Single(_notifications.Items);
        Assert.Equal((NotificationType.PasswordReset, _ana.Id, (Guid?)null), (email.Type, email.UserId, email.ReservationId));
        Assert.Equal(("ana@saea.ufrrj.br", "Ana Lima", "Recuperação de senha do SAEA"), (email.RecipientEmail, email.RecipientName, email.Subject));
        Assert.Equal((Now, reset.ExpiresAt), (email.NextAttemptAt, email.ExpiresAt));
        Assert.Equal(reset.TokenHash, PasswordResetToken.HashOf(TokenSentTo()));
        Assert.Equal(1, _unitOfWork.Saves);
    }

    [Fact]
    public async Task Email_traz_o_link_a_validade_e_o_aviso_para_ignorar_o_pedido_que_nao_foi_feito()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));

        var email = Assert.Single(_notifications.Items);
        var link = $"https://saea.exemplo.br/auth/reset-password#token={TokenSentTo()}";
        Assert.Equal($"""
            Olá, Ana Lima.

            Recebemos um pedido para criar uma nova senha para a sua conta no SAEA.

            Conta: ana@saea.ufrrj.br
            Válido até: 07/11/2026 às 12:30

            O link vale por 30 minutos e só pode ser usado uma vez. Se você pedir outro, só o mais recente vai funcionar.

            Para criar a nova senha, acesse {link}

            Se você não pediu a troca de senha, ignore este e-mail: a sua senha atual continua valendo.

            Esta é uma mensagem automática do SAEA, o Sistema de Alocação de Espaço Acadêmico; não é preciso respondê-la.
            """.ReplaceLineEndings("\n"), email.Body);
        Assert.Contains(">Recuperação de senha</h1>", email.HtmlBody);
        Assert.Contains($"<a href=\"{link}\"", email.HtmlBody);
        Assert.Contains(">Criar nova senha</a>", email.HtmlBody);
        Assert.Contains("ignore este e-mail: a sua senha atual continua valendo.</p>", email.HtmlBody);
    }

    [Fact]
    public async Task Log_registra_o_pedido_sem_o_email_nem_o_token()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));

        var entry = Assert.Single(_log.Entries);
        Assert.Equal(("PasswordResetRequested", (object)_ana.Id), (entry.EventId.Name, entry.Properties["UserId"]));
        var values = entry.Properties.Values.Select(v => v?.ToString() ?? "").ToList();
        Assert.DoesNotContain(values, v => v.Contains("ana@saea.ufrrj.br") || v.Contains(TokenSentTo()));
    }

    [Theory]
    [InlineData("ninguem@saea.ufrrj.br", false)]
    [InlineData("ana@saea.ufrrj.br", true)]
    public async Task Email_sem_conta_ou_de_conta_inativa_nao_recebe_nada(string email, bool deactivate)
    {
        if (deactivate)
            _ana.Deactivate();

        await _service.RequestAsync(new ForgotPasswordRequest(email));

        Assert.Empty(_tokens.Items);
        Assert.Empty(_notifications.Items);
        Assert.Empty(_log.Entries);
    }

    [Fact]
    public async Task Pedido_repetido_em_menos_de_um_minuto_nao_manda_outro_email()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));
        _clock.UtcNow = Now.AddSeconds(59);

        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));

        Assert.Single(_tokens.Items);
        Assert.Single(_notifications.Items);
    }

    [Fact]
    public async Task Pedido_novo_encerra_o_link_anterior()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));
        _clock.UtcNow = Now.AddMinutes(2);

        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));

        Assert.Equal(2, _notifications.Items.Count);
        Assert.Equal([false, true], _tokens.Items.Select(t => t.IsValidAt(_clock.UtcNow)));
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ResetAsync(new NewPasswordRequest(TokenSentTo(0), "Nova@1234")));
        Assert.Equal(ErrorCodes.PasswordResetInvalidLink, ex.Code);
    }

    [Fact]
    public async Task Com_o_envio_de_emails_desligado_o_pedido_e_recusado()
    {
        _email.Enabled = false;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br")));

        Assert.Equal(ErrorCodes.PasswordResetUnavailable, ex.Code);
        Assert.Empty(_tokens.Items);
    }

    [Fact]
    public async Task Pedido_com_email_invalido_e_rejeitado()
        => await Assert.ThrowsAsync<ValidationException>(() => _service.RequestAsync(new ForgotPasswordRequest("ana")));

    [Fact]
    public async Task Link_valido_troca_a_senha_e_deixa_de_valer()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));
        _clock.UtcNow = Now.AddMinutes(10);
        _log.Entries.Clear();

        await _service.ResetAsync(new NewPasswordRequest(TokenSentTo(), "Nova@1234"));

        Assert.Equal("hash:Nova@1234", _ana.PasswordHash);
        var reset = Assert.Single(_tokens.Items);
        Assert.Equal(Now.AddMinutes(10), reset.UsedAt);
        Assert.Equal(("PasswordResetCompleted", (object)_ana.Id), (Assert.Single(_log.Entries).EventId.Name, _log.Entries[0].Properties["UserId"]));
        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ResetAsync(new NewPasswordRequest(TokenSentTo(), "Outra@1234")));
        Assert.Equal("hash:Nova@1234", _ana.PasswordHash);
    }

    [Fact]
    public async Task Troca_da_senha_encerra_os_outros_links_do_usuario()
    {
        var other = PasswordResetToken.Issue(_ana.Id, Now.AddMinutes(-5), out _);
        _tokens.Add(other);
        _clock.UtcNow = Now.AddMinutes(2);
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));
        var stray = PasswordResetToken.Issue(_ana.Id, Now.AddMinutes(2), out _);
        _tokens.Add(stray);

        await _service.ResetAsync(new NewPasswordRequest(TokenSentTo(), "Nova@1234"));

        Assert.All(_tokens.Items, t => Assert.False(t.IsValidAt(_clock.UtcNow)));
    }

    [Fact]
    public async Task Link_expirado_e_recusado_sem_trocar_a_senha()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));
        _clock.UtcNow = Now.AddMinutes(30);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ResetAsync(new NewPasswordRequest(TokenSentTo(), "Nova@1234")));

        Assert.Equal(ErrorCodes.PasswordResetInvalidLink, ex.Code);
        Assert.Equal("hash:Antiga@123", _ana.PasswordHash);
    }

    [Fact]
    public async Task Token_desconhecido_e_recusado()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ResetAsync(new NewPasswordRequest("inventado", "Nova@1234")));

        Assert.Equal(ErrorCodes.PasswordResetInvalidLink, ex.Code);
    }

    [Fact]
    public async Task Conta_inativada_depois_do_pedido_nao_troca_a_senha()
    {
        await _service.RequestAsync(new ForgotPasswordRequest("ana@saea.ufrrj.br"));
        _ana.Deactivate();

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ResetAsync(new NewPasswordRequest(TokenSentTo(), "Nova@1234")));

        Assert.Equal("hash:Antiga@123", _ana.PasswordHash);
    }

    [Theory]
    [InlineData("", "Nova@1234")]
    [InlineData("token", "curta1")]
    public async Task Nova_senha_segue_as_regras_do_cadastro(string token, string password)
        => await Assert.ThrowsAsync<ValidationException>(() => _service.ResetAsync(new NewPasswordRequest(token, password)));

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hash:{password}";
        public bool Verify(string password, string hash) => hash == $"hash:{password}";
    }

    private sealed class FakeUsers : InMemoryRepository<User>, IUserRepository
    {
        public User AddUser(User user)
        {
            Add(user);
            return user;
        }

        public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken ct = default)
            => Task.FromResult(Items.FirstOrDefault(u => u.Email == normalizedEmail));

        public Task<bool> ExistsByEmailAsync(string normalizedEmail, CancellationToken ct = default)
            => Task.FromResult(Items.Any(u => u.Email == normalizedEmail));

        public Task<PagedResult<User>> SearchAsync(UserSearch search, CancellationToken ct = default)
            => throw new NotSupportedException("A busca de usuários é coberta pelos testes de integração.");
    }

    private sealed class FakeResetTokens : InMemoryRepository<PasswordResetToken>, IPasswordResetTokenRepository
    {
        public Task<PasswordResetToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default)
            => Task.FromResult(Items.FirstOrDefault(t => t.TokenHash == tokenHash));

        public Task<IReadOnlyList<PasswordResetToken>> ListValidAsync(Guid userId, DateTime utcNow, CancellationToken ct = default)
            => Task.FromResult<IReadOnlyList<PasswordResetToken>>(Items.Where(t => t.UserId == userId && t.IsValidAt(utcNow)).ToList());

        public Task<DateTime?> LastRequestedAtAsync(Guid userId, CancellationToken ct = default)
            => Task.FromResult(Items.Where(t => t.UserId == userId).Max(t => (DateTime?)t.CreatedAt));
    }
}
