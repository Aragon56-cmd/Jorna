using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JORN.APP.Migrations
{
    /// <inheritdoc />
    public partial class tokenDataLogic : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "refreshToken",
                table: "usuarios",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "refreshTokenExpiryTime",
                table: "usuarios",
                type: "timestamp without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "refreshToken",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "refreshTokenExpiryTime",
                table: "usuarios");
        }
    }
}
