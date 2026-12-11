using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Tests
{
    /// <summary>
    /// ENTITIES katmanı testleri: kalıtım, çok biçimlilik ve kapsülleme kuralları.
    ///
    /// [Fact]   : tek bir durumu test eder.
    /// [Theory] : aynı testi [InlineData] ile verilen farklı değerlerle tekrar tekrar çalıştırır.
    /// Her test üç adımdan oluşur: Hazırla (Arrange) - Çalıştır (Act) - Doğrula (Assert).
    /// </summary>
    public class VarlikTestleri
    {
        // ---------------- Bilet: fabrika ve çok biçimlilik ----------------

        [Theory]
        [InlineData(BiletTuru.Tam, typeof(TamBilet))]
        [InlineData(BiletTuru.Ogrenci, typeof(OgrenciBilet))]
        [InlineData(BiletTuru.MuzeKart, typeof(MuzeKartBilet))]
        public void Fabrika_TureGoreDogruSinifiUretir(BiletTuru tur, Type beklenenSinif)
        {
            Bilet bilet = BiletFabrikasi.Olustur(tur);

            Assert.IsType(beklenenSinif, bilet);
            Assert.Equal(tur, bilet.Tur);
        }

        [Theory]
        [InlineData(BiletTuru.Tam, 400, 400)]
        [InlineData(BiletTuru.Ogrenci, 400, 200)]       // %50 indirim
        [InlineData(BiletTuru.Ogrenci, 150, 75)]
        [InlineData(BiletTuru.MuzeKart, 400, 0)]        // ücretsiz
        public void FiyatHesapla_HerTurKendiKuraliylaHesaplar(BiletTuru tur, decimal taban, decimal beklenen)
        {
            // Değişkenin türü soyut "Bilet"; hangi FiyatHesapla'nın çalışacağına nesnenin kendisi karar verir.
            Bilet bilet = BiletFabrikasi.Olustur(tur);

            Assert.Equal(beklenen, bilet.FiyatHesapla(taban));
        }

        [Fact]
        public void MuzeKart_AciklamasindaUcretsizYazar()
        {
            // virtual BiletAciklamasi() MuzeKartBilet'te ezildi (override)
            Assert.Equal("Müzekart bileti - Ücretsiz", new MuzeKartBilet().BiletAciklamasi());
        }

        // ---------------- Etkinlik: kapsülleme ----------------

        [Fact]
        public void Etkinlik_NegatifKontenjanKabulEtmez()
        {
            var etkinlik = new Etkinlik();

            Assert.Throws<ArgumentException>(() => etkinlik.Kontenjan = -1);
        }

        [Fact]
        public void Etkinlik_NegatifUcretKabulEtmez()
        {
            var etkinlik = new Etkinlik();

            Assert.Throws<ArgumentException>(() => etkinlik.Ucret = -50);
        }

        [Fact]
        public void Etkinlik_KalanYerVeDolulukDogruHesaplanir()
        {
            var etkinlik = new Etkinlik { Kontenjan = 10 };
            etkinlik.Biletler.Add(new TamBilet());
            etkinlik.Biletler.Add(new OgrenciBilet());
            etkinlik.Biletler.Add(new MuzeKartBilet());

            Assert.Equal(3, etkinlik.SatilanBilet);
            Assert.Equal(7, etkinlik.KalanYer);
            Assert.Equal("3 / 10", etkinlik.DolulukMetni);
        }

        // ---------------- Kişi: kapsülleme ve çok biçimli BilgiOzeti ----------------

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Kisi_BosAdKabulEtmez(string ad)
        {
            var ziyaretci = new Ziyaretci();

            Assert.Throws<ArgumentException>(() => ziyaretci.Ad = ad);
        }

        [Fact]
        public void Kisi_AdinBasindakiVeSonundakiBosluklariTemizler()
        {
            var ziyaretci = new Ziyaretci { Ad = "  Elif ", Soyad = " Kaya  " };

            Assert.Equal("Elif Kaya", ziyaretci.AdSoyad);
        }

        [Fact]
        public void BilgiOzeti_HerKisiTurundeFarkliCalisir()
        {
            Kisi ziyaretci = new Ziyaretci { Ad = "Elif", Soyad = "Kaya", OgrenciMi = true, MuzeKartVarMi = true };
            Kisi sanatci = new Sanatci { Ad = "Gustave", Soyad = "Courbet", DogumYili = 1819, OlumYili = 1877, Uyruk = "Fransız" };

            Assert.Equal("Elif Kaya - Öğrenci, Müzekart", ziyaretci.BilgiOzeti());
            Assert.Equal("Gustave Courbet (1819-1877) - Fransız", sanatci.BilgiOzeti());
        }

        // ---------------- Sergi: hesaplanan özellikler ----------------

        [Fact]
        public void Sergi_BitisTarihiYoksaKalicidirVeAciktir()
        {
            var sergi = new Sergi { BaslangicTarihi = DateTime.Today.AddYears(-1), BitisTarihi = null };

            Assert.True(sergi.KaliciMi);
            Assert.True(sergi.AktifMi);
            Assert.Equal("Kalıcı sergi", sergi.TarihAraligi);
        }

        [Fact]
        public void Sergi_BitisTarihiGectiyseKapalidir()
        {
            var sergi = new Sergi
            {
                BaslangicTarihi = DateTime.Today.AddMonths(-3),
                BitisTarihi = DateTime.Today.AddDays(-1)
            };

            Assert.False(sergi.AktifMi);
        }
    }
}
