using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PractitionerService.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261203123707_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "IdempotencyRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                RequestPath = table.Column<string>(type: "text", nullable: false),
                ResponseStatusCode = table.Column<int>(type: "integer", nullable: false),
                ResponseBody = table.Column<string>(type: "text", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_IdempotencyRecords", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Practitioners",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FirstName = table.Column<string>(type: "text", nullable: false),
                LastName = table.Column<string>(type: "text", nullable: false),
                Phone = table.Column<string>(type: "text", nullable: false),
                Speciality = table.Column<string>(type: "text", nullable: false),
                PlaceOfWork = table.Column<string>(type: "text", nullable: false),
                Email = table.Column<string>(type: "text", nullable: false),
                IsActive = table.Column<bool>(type: "boolean", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                Version = table.Column<int>(type: "integer", nullable: false),
                SourceEventId = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Practitioners", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Practitioners_IsActive",
            table: "Practitioners",
            column: "IsActive");

        migrationBuilder.CreateIndex(
            name: "IX_Practitioners_SourceEventId",
            table: "Practitioners",
            column: "SourceEventId",
            unique: true,
            filter: "\"SourceEventId\" IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "IdempotencyRecords");

        migrationBuilder.DropTable(
            name: "Practitioners");
    }
}
