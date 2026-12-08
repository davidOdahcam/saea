using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Saea.Infra.Persistence;

/// <summary>
/// Usada só pelas ferramentas do EF Core (dotnet ef), para gerar migrations sem a connection string
/// real. Para aplicar no banco, informe <c>--connection</c> ou a variável de ambiente
/// <c>SAEA_DESIGN_CONNECTION</c>.
/// </summary>
public class SaeaDbContextFactory : IDesignTimeDbContextFactory<SaeaDbContext>
{
    private const string PlaceholderConnection = "Server=localhost,1435;Database=Saea;TrustServerCertificate=True";

    public SaeaDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("SAEA_DESIGN_CONNECTION") ?? PlaceholderConnection;
        var options = new DbContextOptionsBuilder<SaeaDbContext>().UseSqlServer(connection).Options;
        return new SaeaDbContext(options);
    }
}
