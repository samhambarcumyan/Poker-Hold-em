using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebPoker.Migrations.Bank;

/// <inheritdoc />
public partial class _20261214190132_InitialBank : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Cards",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CardNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ExpiresOn = table.Column<DateOnly>(type: "date", nullable: false),
                Balance = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Cards", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Transactions",
            columns: table => new
            {
                TransactionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BankCardId = table.Column<int>(type: "int", nullable: false),
                AmountAmd = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Transactions", x => x.TransactionId);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Cards");

        migrationBuilder.DropTable(
            name: "Transactions");
    }
}
