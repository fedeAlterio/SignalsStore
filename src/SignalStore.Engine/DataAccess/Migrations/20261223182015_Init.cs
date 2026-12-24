using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SignalStore.Engine.DataAccess.Migrations;

public partial class Init : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:PostgresExtension:pg_trgm", ",,");

        migrationBuilder.CreateTable(
            name: "indexed_variables",
            columns: table => new
            {
                space_id = table.Column<Guid>(type: "uuid", nullable: false),
                path = table.Column<string>(type: "character varying(808)", maxLength: 808, nullable: false, collation: "C"),
                owner_namespace_path = table.Column<string>(type: "character varying(808)", maxLength: 808, nullable: false),
                type_name = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                search_text = table.Column<string>(type: "text", nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_indexed_variables", x => new { x.space_id, x.path });
            });

        migrationBuilder.CreateTable(
            name: "script_packages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                space_id = table.Column<Guid>(type: "uuid", nullable: false),
                script_kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                fingerprint = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                image = table.Column<byte[]>(type: "bytea", nullable: false),
                scripts = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_script_packages", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "space_partitions",
            columns: table => new
            {
                space_id = table.Column<Guid>(type: "uuid", nullable: false),
                namespace_path = table.Column<string>(type: "character varying(808)", maxLength: 808, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_space_partitions", x => new { x.space_id, x.namespace_path });
            });

        migrationBuilder.CreateTable(
            name: "spaces",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                deletion_requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_spaces", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "indexed_variable_tags",
            columns: table => new
            {
                space_id = table.Column<Guid>(type: "uuid", nullable: false),
                tag = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "C"),
                path = table.Column<string>(type: "character varying(808)", maxLength: 808, nullable: false, collation: "C")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_indexed_variable_tags", x => new { x.space_id, x.tag, x.path });
                table.ForeignKey(
                    name: "FK_indexed_variable_tags_indexed_variables_space_id_path",
                    columns: x => new { x.space_id, x.path },
                    principalTable: "indexed_variables",
                    principalColumns: new[] { "space_id", "path" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_indexed_variable_tags_space_id_path",
            table: "indexed_variable_tags",
            columns: new[] { "space_id", "path" });

        migrationBuilder.CreateIndex(
            name: "IX_indexed_variables_search_text",
            table: "indexed_variables",
            column: "search_text")
            .Annotation("Npgsql:IndexMethod", "gin")
            .Annotation("Npgsql:IndexOperators", new[] { "gin_trgm_ops" });

        migrationBuilder.CreateIndex(
            name: "IX_indexed_variables_space_id_created_at_path",
            table: "indexed_variables",
            columns: new[] { "space_id", "created_at", "path" });

        migrationBuilder.CreateIndex(
            name: "IX_indexed_variables_space_id_owner_namespace_path",
            table: "indexed_variables",
            columns: new[] { "space_id", "owner_namespace_path" });

        migrationBuilder.CreateIndex(
            name: "IX_script_packages_space_id",
            table: "script_packages",
            column: "space_id");

        migrationBuilder.CreateIndex(
            name: "IX_spaces_name",
            table: "spaces",
            column: "name",
            unique: true,
            filter: "deletion_requested_at IS NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "indexed_variable_tags");

        migrationBuilder.DropTable(
            name: "script_packages");

        migrationBuilder.DropTable(
            name: "space_partitions");

        migrationBuilder.DropTable(
            name: "spaces");

        migrationBuilder.DropTable(
            name: "indexed_variables");

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:PostgresExtension:pg_trgm", ",,");
    }
}
