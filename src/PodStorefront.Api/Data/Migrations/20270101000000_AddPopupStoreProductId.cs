using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PodStorefront.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20270101000000_AddPopupStoreProductId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PopupStoreProductId",
            table: "Products",
            type: "character varying(80)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "PopupStoreProductId",
            table: "Products");
    }
}