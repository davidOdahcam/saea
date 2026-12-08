namespace Saea.Api.IntegrationTests.Infrastructure;

public static class RepositoryPaths
{
    private static readonly Lazy<string> Root = new(() =>
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "compose.yml")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Raiz do repositório (compose.yml) não encontrada.");
    });

    public static string SqlScript(string fileName) => Path.Combine(Root.Value, "scripts", "sql", fileName);
}
