using Microsoft.EntityFrameworkCore;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Enums;
using Saea.Domain.Users;
using Saea.Domain.Users.Entities;
using Saea.Infra.Persistence;
using Saea.Infra.Persistence.Repositories;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class UserSearchTests(SaeaApiFactory factory)
{
    /// <summary>Marca única para isolar os usuários deste teste dos demais no banco compartilhado.</summary>
    private readonly string _tag = Guid.NewGuid().ToString("N")[..8];

    private async Task<User> AddAsync(string name, UserRole role = UserRole.Member, bool active = true)
    {
        var buildingId = role == UserRole.Manager ? (await factory.CreateBuildingAsync()).Id : (Guid?)null;
        await using var db = NewContext();
        var user = new User($"{name.Split(' ')[0].ToLowerInvariant()}.{_tag}@saea.ufrrj.br", $"{name} {_tag}", "hash", role, buildingId);
        if (!active) user.Deactivate();
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    private SaeaDbContext NewContext()
    {
        _ = factory.Services;
        return new SaeaDbContext(new DbContextOptionsBuilder<SaeaDbContext>().UseSqlServer(factory.ConnectionString).Options);
    }

    private async Task<(IReadOnlyList<string> Names, int Total)> SearchAsync(string? query = null, UserRole? role = null, bool? active = null, int page = 1, int pageSize = 10)
    {
        await using var db = NewContext();
        var result = await new UserRepository(db).SearchAsync(new UserSearch(query ?? _tag, role, active, page, pageSize));
        return (result.Items.Select(u => u.FullName.Replace($" {_tag}", "")).ToList(), result.Total);
    }

    [Fact]
    public async Task Busca_pelo_nome_ou_pelo_email_sem_diferenciar_maiusculas()
    {
        await AddAsync("Ana Souza");
        await AddAsync("Bruno Lima");

        Assert.Equal(["Ana Souza", "Bruno Lima"], (await SearchAsync()).Names);
        Assert.Equal(["Bruno Lima"], (await SearchAsync($"BRUNO LIMA {_tag}")).Names);
        Assert.Equal(["Ana Souza"], (await SearchAsync($"ANA.{_tag.ToUpperInvariant()}@SAEA.UFRRJ")).Names);
    }

    [Fact]
    public async Task Filtra_por_papel_e_por_situacao()
    {
        await AddAsync("Ana Souza");
        await AddAsync("Carla Dias", UserRole.Manager);
        await AddAsync("Davi Rocha", UserRole.Manager, active: false);

        Assert.Equal(["Carla Dias", "Davi Rocha"], (await SearchAsync(role: UserRole.Manager)).Names);
        Assert.Equal(["Carla Dias"], (await SearchAsync(role: UserRole.Manager, active: true)).Names);
        Assert.Equal(["Davi Rocha"], (await SearchAsync(active: false)).Names);
    }

    [Fact]
    public async Task Pagina_os_resultados_em_ordem_de_nome_com_o_total()
    {
        foreach (var name in new[] { "Elisa Prado", "Bruno Lima", "Ana Souza", "Davi Rocha", "Carla Dias" })
            await AddAsync(name);

        var first = await SearchAsync(pageSize: 2);
        var third = await SearchAsync(page: 3, pageSize: 2);

        Assert.Equal(["Ana Souza", "Bruno Lima"], first.Names);
        Assert.Equal(["Elisa Prado"], third.Names);
        Assert.All([first.Total, third.Total], total => Assert.Equal(5, total));
    }
}
