using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mps2024.Project.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EgitmenVePlanlama_202612081 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "InstructorId",
                table: "Customers",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPrivate",
                table: "ClassSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "ShowAsFull",
                table: "ClassSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "StudioSettings",
                columns: new[] { "id", "Description", "Key", "Value" },
                values: new object[,]
                {
                    { 11, "Sitede ders programı gösterilsin (Hayır ise yalnız İçerik > Ders programı > \"Program kapalıyken yazı\" görünür; o da boşsa sayfa ve menü bağlantısı gizlenir)", "SiteScheduleVisible", "false" },
                    { 12, "Paketinde kaç ders kalınca müşteriye yenileme bildirimi gitsin (2 yazılırsa 2 ve 1 ders kalınca ayrı ayrı gider)", "PackageWarnRemaining", "2" },
                    { 13, "Dersten kaç saat önce hatırlatma gitsin (0 = gitmesin; önceki akşam 20:00 hatırlatması ayrıca gider)", "ReminderHoursBefore", "2" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_InstructorId",
                table: "Customers",
                column: "InstructorId");

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_Instructors_InstructorId",
                table: "Customers",
                column: "InstructorId",
                principalTable: "Instructors",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Customers_Instructors_InstructorId",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_InstructorId",
                table: "Customers");

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 13);

            migrationBuilder.DropColumn(
                name: "InstructorId",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "IsPrivate",
                table: "ClassSessions");

            migrationBuilder.DropColumn(
                name: "ShowAsFull",
                table: "ClassSessions");
        }
    }
}
