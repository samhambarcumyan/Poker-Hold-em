using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebPoker.Migrations.Bank;

/// <inheritdoc />
public partial class _20261215145040_AddPlayerAndConfirmation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "CodeExpiresAt",
            table: "Transactions",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ConfirmationCode",
            table: "Transactions",
            type: "nvarchar(6)",
            maxLength: 6,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "PlayerId",
            table: "Transactions",
            type: "int",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CodeExpiresAt",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "ConfirmationCode",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "PlayerId",
            table: "Transactions");
    }
}
