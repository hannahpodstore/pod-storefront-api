using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PodStorefront.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261229120301_AddProductTags : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<List<string>>(
            name: "Tags",
            table: "Products",
            type: "text[]",
            nullable: false,
            defaultValueSql: "'{}'::text[]");

        migrationBuilder.CreateIndex(
            name: "IX_Products_Tags",
            table: "Products",
            column: "Tags")
            .Annotation("Npgsql:IndexMethod", "gin");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Products_Tags",
            table: "Products");

        migrationBuilder.DropColumn(
            name: "Tags",
            table: "Products");
    }
}
