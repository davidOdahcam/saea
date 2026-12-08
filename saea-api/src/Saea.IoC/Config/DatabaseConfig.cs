using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Saea.Infra.Persistence;

namespace Saea.IoC.Config;

public static class DatabaseConfig
{
    public static async Task ApplyMigrationsAsync(this IHost app)
    {
        var configuration = app.Services.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue("Database:ApplyMigrationsOnStartup", defaultValue: true))
            return;

        using var scope = app.Services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseConfig));
        var db = scope.ServiceProvider.GetRequiredService<SaeaDbContext>();

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        if (pending.Count > 0)
            logger.LogInformation("Aplicando {Quantidade} migration(s): {Migrations}", pending.Count, string.Join(", ", pending));

        await db.Database.MigrateAsync();
    }
}
