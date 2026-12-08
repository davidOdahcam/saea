using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Saea.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCheckIn : Migration
    {
        private const string NewCheckInCodeSql = "LOWER(REPLACE(CONVERT(char(36), NEWID()), '-', ''))";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CheckedInAt",
                table: "Reservations",
                type: "datetime2",
                nullable: true);

            // Salas e mesas já cadastradas recebem códigos distintos, linha a linha, antes de a coluna
            // virar obrigatória e única; as inseridas depois sem código recebem o valor padrão.
            foreach (var table in new[] { "Rooms", "Desks" })
            {
                migrationBuilder.AddColumn<string>(
                    name: "CheckInCode",
                    table: table,
                    type: "nvarchar(32)",
                    maxLength: 32,
                    nullable: true);

                migrationBuilder.Sql($"UPDATE [{table}] SET [CheckInCode] = {NewCheckInCodeSql} WHERE [CheckInCode] IS NULL;");

                migrationBuilder.AlterColumn<string>(
                    name: "CheckInCode",
                    table: table,
                    type: "nvarchar(32)",
                    maxLength: 32,
                    nullable: false,
                    defaultValueSql: NewCheckInCodeSql,
                    oldClrType: typeof(string),
                    oldType: "nvarchar(32)",
                    oldMaxLength: 32,
                    oldNullable: true);

                migrationBuilder.CreateIndex(
                    name: $"IX_{table}_CheckInCode",
                    table: table,
                    column: "CheckInCode",
                    unique: true);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Rooms_CheckInCode",
                table: "Rooms");

            migrationBuilder.DropIndex(
                name: "IX_Desks_CheckInCode",
                table: "Desks");

            migrationBuilder.DropColumn(
                name: "CheckInCode",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "CheckedInAt",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "CheckInCode",
                table: "Desks");
        }
    }
}
