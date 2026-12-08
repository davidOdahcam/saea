using Saea.Application.Auth;

namespace Saea.Application.Tests.Auth;

public class UserRulesTests
{
    private readonly RegisterRequestValidator _validator = new();

    private static RegisterRequest Valid() => new("Ana Lima", "ana@saea.ufrrj.br", "Senha@123");

    [Theory]
    [InlineData(3, true)]
    [InlineData(2, false)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public void Nome_completo_deve_ter_entre_3_e_120_caracteres(int length, bool valid)
        => Assert.Equal(valid, _validator.Validate(Valid() with { FullName = new string('a', length) }).IsValid);

    [Theory]
    [InlineData(8, true)]
    [InlineData(7, false)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Senha_deve_ter_entre_8_e_100_caracteres(int length, bool valid)
        => Assert.Equal(valid, _validator.Validate(Valid() with { Password = new string('x', length) }).IsValid);

    [Fact]
    public void Email_acima_de_180_caracteres_e_rejeitado()
    {
        var email = new string('a', 168) + "@saea.ufrrj.br";

        Assert.False(_validator.Validate(Valid() with { Email = email }).IsValid);
    }

    [Fact]
    public void Mensagens_de_validacao_sao_em_portugues()
    {
        new Microsoft.Extensions.DependencyInjection.ServiceCollection().AddApplication();

        var result = _validator.Validate(Valid() with { Password = "123" });

        var message = Assert.Single(result.Errors).ErrorMessage;
        Assert.Contains("Senha", message);
        Assert.Contains("caracteres", message);
    }
}
