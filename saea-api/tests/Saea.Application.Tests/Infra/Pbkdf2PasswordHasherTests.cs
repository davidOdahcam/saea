using Saea.Infra.Services;

namespace Saea.Application.Tests.Infra;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Senha_correta_e_verificada_e_senha_errada_e_recusada()
    {
        var hash = _hasher.Hash("Senha@123");

        Assert.True(_hasher.Verify("Senha@123", hash));
        Assert.False(_hasher.Verify("senha@123", hash));
    }

    [Fact]
    public void Hashes_da_mesma_senha_diferem_pelo_salt()
        => Assert.NotEqual(_hasher.Hash("Senha@123"), _hasher.Hash("Senha@123"));

    [Fact]
    public void Hash_nao_contem_a_senha_e_registra_os_parametros()
    {
        var hash = _hasher.Hash("Senha@123");

        Assert.DoesNotContain("Senha@123", hash);
        Assert.StartsWith("v1.100000.", hash);
    }

    [Fact]
    public void Verifica_os_hashes_da_carga_inicial()
    {
        const string seedHash = "v1.100000.hctXZilMkaB+7IGobIdoCg==.j6JnXN27G8Pj8rvDjfqubo/KSsj7lVRjhPwSCUuULnw=";

        Assert.True(_hasher.Verify("Admin@123", seedHash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("texto-qualquer")]
    [InlineData("v2.100000.c2FsdA==.aGFzaA==")]
    [InlineData("v1.abc.c2FsdA==.aGFzaA==")]
    [InlineData("v1.100000.%%%.aGFzaA==")]
    public void Formato_invalido_e_recusado_sem_excecao(string hash)
        => Assert.False(_hasher.Verify("Admin@123", hash));
}
