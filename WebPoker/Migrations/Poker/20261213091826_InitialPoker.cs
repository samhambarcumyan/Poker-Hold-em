using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebPoker.Migrations.Poker;

/// <inheritdoc />
public partial class _20261213091826_InitialPoker : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Players",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Nickname = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Password = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Points = table.Column<long>(type: "bigint", nullable: false),
                Raiting = table.Column<int>(type: "int", nullable: false),
                Wins = table.Column<int>(type: "int", nullable: false),
                AccountStatus = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Players", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Card",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CardPower = table.Column<int>(type: "int", nullable: false),
                CardRank = table.Column<int>(type: "int", nullable: false),
                CardSuit = table.Column<int>(type: "int", nullable: false),
                PlayerId = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Card", x => x.Id);
                table.ForeignKey(
                    name: "FK_Card_Players_PlayerId",
                    column: x => x.PlayerId,
                    principalTable: "Players",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Card_PlayerId",
            table: "Card",
            column: "PlayerId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Card");

        migrationBuilder.DropTable(
            name: "Players");
    }
}
