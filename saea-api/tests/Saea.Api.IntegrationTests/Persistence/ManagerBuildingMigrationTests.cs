using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Saea.Api.IntegrationTests.Infrastructure;
using Saea.Domain.Enums;
using Saea.Infra.Persistence;

namespace Saea.Api.IntegrationTests.Persistence;

[Collection(nameof(ApiCollection))]
public class ManagerBuildingMigrationTests(SaeaApiFactory factory)
{
    private const string MigrationBefore = "20261107194842_AddPasswordReset";

    private async Task<SaeaDbContext> CreateDatabaseBeforeAsync(string name)
    {
        var db = new SaeaDbContext(new DbContextOptionsBuilder<SaeaDbContext>().UseSqlServer(factory.ConnectionStringFor(name)).Options);
        await db.Database.EnsureDeletedAsync();
        await db.GetService<IMigrator>().MigrateAsync(MigrationBefore);
        return db;
    }

    [Fact]
    public async Task Gestores_existentes_ficam_com_o_primeiro_edificio_e_a_restricao_passa_a_valer()
    {
        await using var db = await CreateDatabaseBeforeAsync("SaeaManagerBuildingMigrationTests");
        Guid library = Guid.NewGuid(), annex = Guid.NewGuid(), admin = Guid.NewGuid(), manager = Guid.NewGuid(), member = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO Buildings (Id, Code, Name, MinAdvanceMinutes, MaxAdvanceDays, SlotMinutes, CreatedAt)
                VALUES ({annex}, 'ZZZ', N'Anexo', 5, 30, 30, SYSUTCDATETIME()),
                       ({library}, 'BCP', N'Biblioteca Central', 5, 30, 30, SYSUTCDATETIME());
            INSERT INTO Users (Id, Email, FullName, PasswordHash, Role, IsActive, CreatedAt)
                VALUES ({admin}, 'admin@saea.ufrrj.br', N'Administração', 'hash', 3, 1, SYSUTCDATETIME()),
                       ({manager}, 'gestor@saea.ufrrj.br', N'Gestora', 'hash', 2, 1, SYSUTCDATETIME()),
                       ({member}, 'aluno@saea.ufrrj.br', N'Aluno', 'hash', 1, 1, SYSUTCDATETIME());
            """);

        await db.GetService<IMigrator>().MigrateAsync();

        var users = await db.Users.AsNoTracking().ToDictionaryAsync(u => u.Id, u => (u.Role, u.BuildingId));
        Assert.Equal((UserRole.Manager, (Guid?)library), users[manager]);
        Assert.Equal((UserRole.Admin, (Guid?)null), users[admin]);
        Assert.Equal((UserRole.Member, (Guid?)null), users[member]);

        await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlAsync($"""
            INSERT INTO Users (Id, Email, FullName, PasswordHash, Role, IsActive, CreatedAt)
                VALUES (NEWID(), 'sem-edificio@saea.ufrrj.br', N'Gestor sem edifício', 'hash', 2, 1, SYSUTCDATETIME())
            """));
        await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlAsync($"""
            INSERT INTO Users (Id, Email, FullName, PasswordHash, Role, BuildingId, IsActive, CreatedAt)
                VALUES (NEWID(), 'membro@saea.ufrrj.br', N'Membro com edifício', 'hash', 1, {library}, 1, SYSUTCDATETIME())
            """));
    }

    [Fact]
    public async Task Sem_edificio_para_vincular_o_gestor_passa_a_membro()
    {
        await using var db = await CreateDatabaseBeforeAsync("SaeaManagerBuildingMigrationEmptyTests");
        var manager = Guid.NewGuid();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO Users (Id, Email, FullName, PasswordHash, Role, IsActive, CreatedAt)
                VALUES ({manager}, 'gestor@saea.ufrrj.br', N'Gestora', 'hash', 2, 1, SYSUTCDATETIME())
            """);

        await db.GetService<IMigrator>().MigrateAsync();

        var user = await db.Users.AsNoTracking().SingleAsync();
        Assert.Equal((manager, UserRole.Member, (Guid?)null), (user.Id, user.Role, user.BuildingId));
    }
}
