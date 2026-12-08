using Saea.Domain.Users.Entities;

namespace Saea.Domain.Tests.Users;

public class PasswordResetTokenTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTime Now = new(2026, 11, 7, 15, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Link_novo_guarda_so_o_hash_do_token_e_vale_por_30_minutos()
    {
        var reset = PasswordResetToken.Issue(UserId, Now, out var token);

        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);
        Assert.Equal(PasswordResetToken.HashOf(token), reset.TokenHash);
        Assert.Matches("^[0-9A-F]{64}$", reset.TokenHash);
        Assert.DoesNotContain(token, reset.TokenHash);
        Assert.Equal((UserId, Now, Now.AddMinutes(30), (DateTime?)null), (reset.UserId, reset.CreatedAt, reset.ExpiresAt, reset.UsedAt));
    }

    [Fact]
    public void Cada_link_tem_um_token_diferente()
    {
        PasswordResetToken.Issue(UserId, Now, out var first);
        PasswordResetToken.Issue(UserId, Now, out var second);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Link_exige_o_usuario()
        => Assert.Throws<ArgumentException>(() => PasswordResetToken.Issue(Guid.Empty, Now, out _));

    [Fact]
    public void Link_vale_ate_o_prazo()
    {
        var reset = PasswordResetToken.Issue(UserId, Now, out _);

        Assert.True(reset.IsValidAt(Now.AddMinutes(29)));
        Assert.False(reset.IsValidAt(Now.AddMinutes(30)));
    }

    [Fact]
    public void Link_so_pode_ser_usado_uma_vez()
    {
        var reset = PasswordResetToken.Issue(UserId, Now, out _);

        reset.Use(Now.AddMinutes(5));

        Assert.Equal(Now.AddMinutes(5), reset.UsedAt);
        Assert.False(reset.IsValidAt(Now.AddMinutes(6)));
        Assert.Throws<InvalidOperationException>(() => reset.Use(Now.AddMinutes(6)));
    }

    [Fact]
    public void Link_expirado_nao_pode_ser_usado()
    {
        var reset = PasswordResetToken.Issue(UserId, Now, out _);

        Assert.Throws<InvalidOperationException>(() => reset.Use(Now.AddMinutes(31)));
    }

    [Fact]
    public void Link_encerrado_antes_do_prazo_deixa_de_valer()
    {
        var reset = PasswordResetToken.Issue(UserId, Now, out _);

        reset.Revoke(Now.AddMinutes(10));

        Assert.Equal(Now.AddMinutes(10), reset.ExpiresAt);
        Assert.False(reset.IsValidAt(Now.AddMinutes(10)));
    }

    [Fact]
    public void Encerrar_um_link_usado_nao_muda_nada()
    {
        var reset = PasswordResetToken.Issue(UserId, Now, out _);
        reset.Use(Now.AddMinutes(5));

        reset.Revoke(Now.AddMinutes(10));

        Assert.Equal((Now.AddMinutes(30), (DateTime?)Now.AddMinutes(5)), (reset.ExpiresAt, reset.UsedAt));
    }
}
