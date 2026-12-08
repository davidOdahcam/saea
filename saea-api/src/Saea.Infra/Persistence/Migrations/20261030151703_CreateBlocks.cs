using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Saea.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateBlocks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Blocks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TargetType = table.Column<int>(type: "int", nullable: false),
                    PavilionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeskId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EndedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Blocks", x => x.Id);
                    table.CheckConstraint("CK_Blocks_Target", "([TargetType] = 1 AND [PavilionId] IS NOT NULL AND [RoomId] IS NULL AND [DeskId] IS NULL) OR ([TargetType] = 2 AND [RoomId] IS NOT NULL AND [PavilionId] IS NULL AND [DeskId] IS NULL) OR ([TargetType] = 3 AND [DeskId] IS NOT NULL AND [PavilionId] IS NULL AND [RoomId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_Blocks_Desks_DeskId",
                        column: x => x.DeskId,
                        principalTable: "Desks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Blocks_Pavilions_PavilionId",
                        column: x => x.PavilionId,
                        principalTable: "Pavilions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Blocks_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Blocks_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Blocks_Users_EndedById",
                        column: x => x.EndedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_CreatedById",
                table: "Blocks",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_DeskId",
                table: "Blocks",
                column: "DeskId");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_EndedById",
                table: "Blocks",
                column: "EndedById");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_PavilionId",
                table: "Blocks",
                column: "PavilionId");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_RoomId",
                table: "Blocks",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_Blocks_StartsAt",
                table: "Blocks",
                column: "StartsAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Blocks");
        }
    }
}
