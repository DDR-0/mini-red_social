using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace mini_red_social1.Migrations
{
    /// <inheritdoc />
    public partial class PermisosPorGrupo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "admin_screens",
                table: "Roles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "api_read",
                table: "Roles",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "api_write",
                table: "Roles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "groups_manage",
                table: "Roles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "users_manage",
                table: "Roles",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE [Roles]
                SET [api_read] = 1,
                    [api_write] = 1,
                    [users_manage] = 1,
                    [groups_manage] = 1,
                    [admin_screens] = 1
                WHERE LOWER(LTRIM(RTRIM([nombre]))) IN (N'admin', N'administrator', N'administrador');

                UPDATE [Roles]
                SET [api_read] = 1,
                    [api_write] = 1
                WHERE LOWER(LTRIM(RTRIM([nombre]))) IN (N'editor', N'moderator', N'moderador');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "admin_screens",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "api_read",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "api_write",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "groups_manage",
                table: "Roles");

            migrationBuilder.DropColumn(
                name: "users_manage",
                table: "Roles");
        }
    }
}
