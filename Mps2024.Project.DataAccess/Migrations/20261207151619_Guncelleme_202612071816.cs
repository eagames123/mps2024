using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Mps2024.Project.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class Guncelleme_202612071816 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AbroadTransferConsent",
                table: "Customers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "AbroadTransferConsentAt",
                table: "Customers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "KvkkAydinlatmaOkundu",
                table: "ContactForm",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "YurtDisiAktarimRizasi",
                table: "ContactForm",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "StudioSettings",
                columns: new[] { "id", "Description", "Key", "Value" },
                values: new object[,]
                {
                    { 6, "Veri sorumlusu unvanı (şahıs adı veya şirket unvanı)", "LegalTitle", "Marvel Pilates Studio" },
                    { 7, "Vergi dairesi ve numarası (boşsa gösterilmez)", "LegalTaxInfo", "" },
                    { 8, "Resmi adres", "LegalAddress", "Barbaros Mah., Tophanelioğlu Cad., Sırma Perde Sok., Özyurt Sitesi, A Blok, Daire 2, Altunizade, Üsküdar / İstanbul" },
                    { 9, "Telefon", "LegalPhone", "0216 325 97 00" },
                    { 10, "KVKK başvuruları için e-posta", "LegalEmail", "info@marvelpilatesstudio.com" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "StudioSettings",
                keyColumn: "id",
                keyValue: 10);

            migrationBuilder.DropColumn(
                name: "AbroadTransferConsent",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "AbroadTransferConsentAt",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "KvkkAydinlatmaOkundu",
                table: "ContactForm");

            migrationBuilder.DropColumn(
                name: "YurtDisiAktarimRizasi",
                table: "ContactForm");
        }
    }
}
