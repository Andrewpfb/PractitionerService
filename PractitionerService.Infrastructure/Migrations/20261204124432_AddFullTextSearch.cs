using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;

#nullable disable

namespace PractitionerService.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261204124432_AddFullTextSearch : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<NpgsqlTsVector>(
            name: "SearchVector",
            table: "Practitioners",
            type: "tsvector",
            nullable: true,
            computedColumnSql: "to_tsvector('russian', coalesce(\"FirstName\", '') || ' ' || coalesce(\"LastName\", ''))",
            stored: true);

        migrationBuilder.CreateIndex(
            name: "IX_Practitioners_SearchVector",
            table: "Practitioners",
            column: "SearchVector")
            .Annotation("Npgsql:IndexMethod", "GIN");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Practitioners_SearchVector",
            table: "Practitioners");

        migrationBuilder.DropColumn(
            name: "SearchVector",
            table: "Practitioners");
    }
}
