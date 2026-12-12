using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.Servisler;

namespace SanatMerkezi.Tests
{
    /// <summary>
    /// BUSINESS katmanı testleri: doğrulama kuralları, şifreleme, rapor tarih kontrolü.
    /// Bu testler veritabanına bağlanmaz.
    /// </summary>
    public class IsKuraliTestleri
    {
        [Theory]
        [InlineData("elif@ornek.com", true)]
        [InlineData("ad.soyad@okul.edu.tr", true)]
        [InlineData("", true)]                   // boş bırakılabilir (zorunlu alan değil)
        [InlineData("elif.ornek.com", false)]    // @ yok
        [InlineData("elif@ornek", false)]        // uzantı yok
        [InlineData("elif @ornek.com", false)]   // boşluk var
        public void Email_GecerliVeGecersizAdresler(string email, bool gecerliMi)
        {
            var hatalar = new List<string>();

            DogrulamaKurallari.EmailKontrol(email, hatalar);

            Assert.Equal(gecerliMi, hatalar.Count == 0);
        }

        [Theory]
        [InlineData("0532 123 45 67", true)]     // 11 hane, boşluklu
        [InlineData("(532) 123-4567", true)]     // 10 hane, parantez ve tireli
        [InlineData("12345", false)]             // çok kısa
        [InlineData("0532 123 45 67 89", false)] // çok uzun
        public void Telefon_HaneSayisiKontrolu(string telefon, bool gecerliMi)
        {
            var hatalar = new List<string>();

            DogrulamaKurallari.TelefonKontrol(telefon, hatalar);

            Assert.Equal(gecerliMi, hatalar.Count == 0);
        }

        [Fact]
        public void Sifre_Sha256IleHashlenir()
        {
            // admin123'ün SHA-256 özeti. Veritabanında şifrenin kendisi değil bu değer saklanıyor.
            Assert.Equal("240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9",
                         SifreYardimcisi.Hashle("admin123"));
        }

        [Fact]
        public void Sifre_AyniSifreHepAyniOzetiVerir_FarkliSifreFarkliOzet()
        {
            Assert.Equal(SifreYardimcisi.Hashle("gise123"), SifreYardimcisi.Hashle("gise123"));
            Assert.NotEqual(SifreYardimcisi.Hashle("gise123"), SifreYardimcisi.Hashle("Gise123"));
        }

        [Theory]
        [InlineData("2026-12-13", "2026-12-07")]   // pazar -> önceki pazartesi
        [InlineData("2026-12-14", "2026-12-14")]   // pazartesi -> kendisi
        [InlineData("2026-12-16", "2026-12-14")]   // çarşamba
        [InlineData("2027-01-02", "2026-12-28")]   // cumartesi, yıl dönümü
        public void Gise_HaftaninPazartesisiDogruBulunur(string gun, string beklenen)
        {
            DateTime sonuc = EtkinlikServisi.HaftaninPazartesisi(DateTime.Parse(gun));

            Assert.Equal(DateTime.Parse(beklenen), sonuc);
        }

        [Fact]
        public void Rapor_BitisBaslangictanOnceyseDogrulamaHatasiVerir()
        {
            // Kontrol veritabanına gitmeden önce yapıldığı için bu test veritabanı olmadan çalışır.
            var servis = new RaporServisi();

            Assert.Throws<DogrulamaException>(() =>
                servis.SatisOzeti(new DateTime(2026, 12, 10), new DateTime(2026, 12, 1)));
        }
    }
}
