using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebPoker.Migrations.Bank;

/// <inheritdoc />
public partial class _20261215092111_AddCvvToBankCard : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CVV",
            table: "Cards",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.Sql("""
        UPDATE Cards
        SET CVV = RIGHT('000' + CAST(ABS(CHECKSUM(NEWID()) % 1000)
        AS VARCHAR(3)), 3)
        """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CVV",
            table: "Cards");
    }
}
