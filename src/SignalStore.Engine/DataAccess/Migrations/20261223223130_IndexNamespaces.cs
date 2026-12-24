using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SignalStore.Engine.DataAccess.Migrations;

/// <inheritdoc />
public partial class IndexNamespaces : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "indexed_namespaces",
            columns: table => new
            {
                space_id = table.Column<Guid>(type: "uuid", nullable: false),
                path = table.Column<string>(type: "character varying(808)", maxLength: 808, nullable: false, collation: "C"),
                owner_namespace_path = table.Column<string>(type: "character varying(808)", maxLength: 808, nullable: false),
                description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                search_text = table.Column<string>(type: "text", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_indexed_namespaces", x => new { x.space_id, x.path });
            });

        migrationBuilder.CreateIndex(
            name: "IX_indexed_namespaces_search_text",
            table: "indexed_namespaces",
            column: "search_text")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_indexed_namespaces_space_id_owner_namespace_path",
            table: "indexed_namespaces",
            columns: new[] { "space_id", "owner_namespace_path" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "indexed_namespaces");
    }
}
