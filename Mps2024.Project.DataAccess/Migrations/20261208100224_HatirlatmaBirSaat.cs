using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mps2024.Project.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class HatirlatmaBirSaat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 13,
                column: "Value",
                value: "1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 13,
                column: "Value",
                value: "2");
        }
    }
}
