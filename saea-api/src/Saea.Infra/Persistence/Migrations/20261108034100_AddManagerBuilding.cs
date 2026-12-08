using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Saea.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddManagerBuilding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BuildingId",
                table: "Users",
                type: "uniqueidentifier",
                nullable: true);

            // Até esta migration o gestor atuava em todos os edifícios. Os gestores já cadastrados ficam com
            // o primeiro edifício pelo código (no SAEA, o único: a Biblioteca Central), que o administrador
            // pode trocar depois; sem edifício para vincular, o gestor passa a membro, antes da restrição.
            migrationBuilder.Sql("UPDATE [Users] SET [BuildingId] = (SELECT TOP (1) [Id] FROM [Buildings] ORDER BY [Code]) WHERE [Role] = 2;");
            migrationBuilder.Sql("UPDATE [Users] SET [Role] = 1 WHERE [Role] = 2 AND [BuildingId] IS NULL;");

            migrationBuilder.CreateIndex(
                name: "IX_Users_BuildingId",
                table: "Users",
                column: "BuildingId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Users_ManagerBuilding",
                table: "Users",
                sql: "([Role] = 2 AND [BuildingId] IS NOT NULL) OR ([Role] <> 2 AND [BuildingId] IS NULL)");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Buildings_BuildingId",
                table: "Users",
                column: "BuildingId",
                principalTable: "Buildings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Buildings_BuildingId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_BuildingId",
                table: "Users");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Users_ManagerBuilding",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "BuildingId",
                table: "Users");
        }
    }
}
