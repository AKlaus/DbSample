using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AK.DbSample.Database.Migrations;

/// <inheritdoc />
public partial class _20261219111825_SyncInvoiceDateType : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<DateOnly>(
            name: "Date",
            table: "Invoices",
            type: "date",
            nullable: false,
            oldClrType: typeof(DateTime),
            oldType: "datetime");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<DateTime>(
            name: "Date",
            table: "Invoices",
            type: "datetime",
            nullable: false,
            oldClrType: typeof(DateOnly),
            oldType: "date");
    }
}
