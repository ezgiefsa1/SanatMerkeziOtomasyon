using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SanatMerkezi.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Merkezler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Adres = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CalismaSaatleri = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Merkezler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Personeller",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciAdi = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SifreHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Rol = table.Column<int>(type: "int", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Personeller", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sanatcilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DogumYili = table.Column<int>(type: "int", nullable: true),
                    OlumYili = table.Column<int>(type: "int", nullable: true),
                    Uyruk = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Biyografi = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sanatcilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ziyaretciler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OgrenciMi = table.Column<bool>(type: "bit", nullable: false),
                    MuzeKartVarMi = table.Column<bool>(type: "bit", nullable: false),
                    BultenAbonesi = table.Column<bool>(type: "bit", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ziyaretciler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sergiler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    BaslangicTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BitisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    MerkezId = table.Column<int>(type: "int", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sergiler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sergiler_Merkezler_MerkezId",
                        column: x => x.MerkezId,
                        principalTable: "Merkezler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Eserler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Yil = table.Column<int>(type: "int", nullable: true),
                    Teknik = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Boyut = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Aciklama = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    EnvanterNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SanatciId = table.Column<int>(type: "int", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Eserler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Eserler_Sanatcilar_SanatciId",
                        column: x => x.SanatciId,
                        principalTable: "Sanatcilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Etkinlikler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Tur = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SureDakika = table.Column<int>(type: "int", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Kontenjan = table.Column<int>(type: "int", nullable: false),
                    Ucret = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    MerkezId = table.Column<int>(type: "int", nullable: false),
                    SergiId = table.Column<int>(type: "int", nullable: true),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Etkinlikler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Etkinlikler_Merkezler_MerkezId",
                        column: x => x.MerkezId,
                        principalTable: "Merkezler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Etkinlikler_Sergiler_SergiId",
                        column: x => x.SergiId,
                        principalTable: "Sergiler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SergiEserleri",
                columns: table => new
                {
                    EserlerId = table.Column<int>(type: "int", nullable: false),
                    SergilerId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SergiEserleri", x => new { x.EserlerId, x.SergilerId });
                    table.ForeignKey(
                        name: "FK_SergiEserleri_Eserler_EserlerId",
                        column: x => x.EserlerId,
                        principalTable: "Eserler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SergiEserleri_Sergiler_SergilerId",
                        column: x => x.SergilerId,
                        principalTable: "Sergiler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Biletler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EtkinlikId = table.Column<int>(type: "int", nullable: false),
                    ZiyaretciId = table.Column<int>(type: "int", nullable: false),
                    SatisTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Fiyat = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    SatanPersonel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    BiletTipi = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Biletler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Biletler_Etkinlikler_EtkinlikId",
                        column: x => x.EtkinlikId,
                        principalTable: "Etkinlikler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Biletler_Ziyaretciler_ZiyaretciId",
                        column: x => x.ZiyaretciId,
                        principalTable: "Ziyaretciler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Biletler_EtkinlikId",
                table: "Biletler",
                column: "EtkinlikId");

            migrationBuilder.CreateIndex(
                name: "IX_Biletler_ZiyaretciId",
                table: "Biletler",
                column: "ZiyaretciId");

            migrationBuilder.CreateIndex(
                name: "IX_Eserler_SanatciId",
                table: "Eserler",
                column: "SanatciId");

            migrationBuilder.CreateIndex(
                name: "IX_Etkinlikler_MerkezId",
                table: "Etkinlikler",
                column: "MerkezId");

            migrationBuilder.CreateIndex(
                name: "IX_Etkinlikler_SergiId",
                table: "Etkinlikler",
                column: "SergiId");

            migrationBuilder.CreateIndex(
                name: "IX_Merkezler_Ad",
                table: "Merkezler",
                column: "Ad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Personeller_KullaniciAdi",
                table: "Personeller",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SergiEserleri_SergilerId",
                table: "SergiEserleri",
                column: "SergilerId");

            migrationBuilder.CreateIndex(
                name: "IX_Sergiler_MerkezId",
                table: "Sergiler",
                column: "MerkezId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Biletler");

            migrationBuilder.DropTable(
                name: "Personeller");

            migrationBuilder.DropTable(
                name: "SergiEserleri");

            migrationBuilder.DropTable(
                name: "Etkinlikler");

            migrationBuilder.DropTable(
                name: "Ziyaretciler");

            migrationBuilder.DropTable(
                name: "Eserler");

            migrationBuilder.DropTable(
                name: "Sergiler");

            migrationBuilder.DropTable(
                name: "Sanatcilar");

            migrationBuilder.DropTable(
                name: "Merkezler");
        }
    }
}
