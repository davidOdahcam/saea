using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Saea.Application.Common.Interfaces;
using Testcontainers.MsSql;

namespace Saea.Api.IntegrationTests.Infrastructure;

public sealed class SaeaApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string TestSecret = "chave-de-teste-com-pelo-menos-32-bytes!!";

    private readonly MsSqlContainer _database = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public string ConnectionString => ConnectionStringFor("SaeaTests");
    public LogCollector Logs { get; } = new();
    public FakeEmailSender Emails { get; } = new();

    public string ConnectionStringFor(string database)
        => new SqlConnectionStringBuilder(_database.GetConnectionString()) { InitialCatalog = database }.ConnectionString;

    public Task InitializeAsync() => _database.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:SaeaDb", ConnectionString);
        builder.UseSetting("Jwt:Secret", TestSecret);
        builder.UseSetting("Email:DispatchIntervalSeconds", "1");
        builder.ConfigureLogging(logging => logging.AddProvider(Logs));

        builder.ConfigureTestServices(services =>
        {
            services.AddControllers().AddApplicationPart(typeof(SaeaApiFactory).Assembly);
            services.AddSingleton<IEmailSender>(Emails);
        });
    }
}
