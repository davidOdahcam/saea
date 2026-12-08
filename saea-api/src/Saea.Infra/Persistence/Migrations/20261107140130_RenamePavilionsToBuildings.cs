using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Saea.Infra.Persistence.Migrations
{
    /// <summary>
    /// Troca "pavilhão" por "edifício" no esquema: a tabela Pavilions passa a ser Buildings e a coluna
    /// PavilionId, BuildingId, com as chaves, os índices e a restrição dos bloqueios. Escrita à mão,
    /// porque o EF não reconhece a troca de nome da tabela e geraria a exclusão dela, perdendo os dados.
    /// </summary>
    public partial class RenamePavilionsToBuildings : Migration
    {
        private const string BlockTargetCheck =
            "([TargetType] = 1 AND [BuildingId] IS NOT NULL AND [RoomId] IS NULL AND [DeskId] IS NULL) OR " +
            "([TargetType] = 2 AND [RoomId] IS NOT NULL AND [BuildingId] IS NULL AND [DeskId] IS NULL) OR " +
            "([TargetType] = 3 AND [DeskId] IS NOT NULL AND [BuildingId] IS NULL AND [RoomId] IS NULL)";

        private const string PreviousBlockTargetCheck =
            "([TargetType] = 1 AND [PavilionId] IS NOT NULL AND [RoomId] IS NULL AND [DeskId] IS NULL) OR " +
            "([TargetType] = 2 AND [RoomId] IS NOT NULL AND [PavilionId] IS NULL AND [DeskId] IS NULL) OR " +
            "([TargetType] = 3 AND [DeskId] IS NOT NULL AND [PavilionId] IS NULL AND [RoomId] IS NULL)";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Chaves estrangeiras, restrição e chave primária saem antes das renomeações e voltam
            // depois, já com os nomes novos.
            migrationBuilder.DropForeignKey(
                name: "FK_Blocks_Pavilions_PavilionId",
                table: "Blocks");

            migrationBuilder.DropForeignKey(
                name: "FK_Floors_Pavilions_PavilionId",
                table: "Floors");

            migrationBuilder.DropForeignKey(
                name: "FK_OperatingHours_Pavilions_PavilionId",
                table: "OperatingHours");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Blocks_Target",
                table: "Blocks");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Pavilions",
                table: "Pavilions");

            migrationBuilder.RenameTable(
                name: "Pavilions",
                newName: "Buildings");

            migrationBuilder.RenameIndex(
                name: "IX_Pavilions_Code",
                table: "Buildings",
                newName: "IX_Buildings_Code");

            migrationBuilder.RenameColumn(
                name: "PavilionId",
                table: "OperatingHours",
                newName: "BuildingId");

            migrationBuilder.RenameIndex(
                name: "IX_OperatingHours_PavilionId_DayOfWeek",
                table: "OperatingHours",
                newName: "IX_OperatingHours_BuildingId_DayOfWeek");

            migrationBuilder.RenameColumn(
                name: "PavilionId",
                table: "Floors",
                newName: "BuildingId");

            migrationBuilder.RenameIndex(
                name: "IX_Floors_PavilionId_Code",
                table: "Floors",
                newName: "IX_Floors_BuildingId_Code");

            migrationBuilder.RenameColumn(
                name: "PavilionId",
                table: "Blocks",
                newName: "BuildingId");

            migrationBuilder.RenameIndex(
                name: "IX_Blocks_PavilionId",
                table: "Blocks",
                newName: "IX_Blocks_BuildingId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Buildings",
                table: "Buildings",
                column: "Id");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Blocks_Target",
                table: "Blocks",
                sql: BlockTargetCheck);

            migrationBuilder.AddForeignKey(
                name: "FK_Blocks_Buildings_BuildingId",
                table: "Blocks",
                column: "BuildingId",
                principalTable: "Buildings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Floors_Buildings_BuildingId",
                table: "Floors",
                column: "BuildingId",
                principalTable: "Buildings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OperatingHours_Buildings_BuildingId",
                table: "OperatingHours",
                column: "BuildingId",
                principalTable: "Buildings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Blocks_Buildings_BuildingId",
                table: "Blocks");

            migrationBuilder.DropForeignKey(
                name: "FK_Floors_Buildings_BuildingId",
                table: "Floors");

            migrationBuilder.DropForeignKey(
                name: "FK_OperatingHours_Buildings_BuildingId",
                table: "OperatingHours");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Blocks_Target",
                table: "Blocks");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Buildings",
                table: "Buildings");

            migrationBuilder.RenameTable(
                name: "Buildings",
                newName: "Pavilions");

            migrationBuilder.RenameIndex(
                name: "IX_Buildings_Code",
                table: "Pavilions",
                newName: "IX_Pavilions_Code");

            migrationBuilder.RenameColumn(
                name: "BuildingId",
                table: "OperatingHours",
                newName: "PavilionId");

            migrationBuilder.RenameIndex(
                name: "IX_OperatingHours_BuildingId_DayOfWeek",
                table: "OperatingHours",
                newName: "IX_OperatingHours_PavilionId_DayOfWeek");

            migrationBuilder.RenameColumn(
                name: "BuildingId",
                table: "Floors",
                newName: "PavilionId");

            migrationBuilder.RenameIndex(
                name: "IX_Floors_BuildingId_Code",
                table: "Floors",
                newName: "IX_Floors_PavilionId_Code");

            migrationBuilder.RenameColumn(
                name: "BuildingId",
                table: "Blocks",
                newName: "PavilionId");

            migrationBuilder.RenameIndex(
                name: "IX_Blocks_BuildingId",
                table: "Blocks",
                newName: "IX_Blocks_PavilionId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Pavilions",
                table: "Pavilions",
                column: "Id");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Blocks_Target",
                table: "Blocks",
                sql: PreviousBlockTargetCheck);

            migrationBuilder.AddForeignKey(
                name: "FK_Blocks_Pavilions_PavilionId",
                table: "Blocks",
                column: "PavilionId",
                principalTable: "Pavilions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Floors_Pavilions_PavilionId",
                table: "Floors",
                column: "PavilionId",
                principalTable: "Pavilions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_OperatingHours_Pavilions_PavilionId",
                table: "OperatingHours",
                column: "PavilionId",
                principalTable: "Pavilions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
