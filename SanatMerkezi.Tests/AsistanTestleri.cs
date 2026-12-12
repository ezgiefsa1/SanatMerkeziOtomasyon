using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.YapayZeka;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Tests
{
    /// <summary>
    /// AI Asistan ekranının testleri: sohbet yanıtının çözümlenmesi ve doğal dille arama filtreleri.
    /// Gerçek yapay zeka çağrılmaz; sadece programın kendi kuralları (istem, JSON okuma, LINQ filtre) test edilir.
    /// </summary>
    public class AsistanTestleri
    {
        private static List<Etkinlik> OrnekEtkinlikler() => new()
        {
            new Etkinlik { Id = 21, Ad = "Aile Turu", Kontenjan = 20, Tarih = new DateTime(2026, 12, 19, 14, 0, 0) },
            new Etkinlik { Id = 22, Ad = "Suluboya Atölyesi", Kontenjan = 12, Tarih = new DateTime(2026, 12, 19, 16, 0, 0) }
        };

        private static List<Eser> OrnekEserler()
        {
            var kordon = new Merkez { Id = 1, Ad = "Kordon" };
            var urla = new Merkez { Id = 2, Ad = "Urla" };
            var halil = new Sanatci { Ad = "Halil", Soyad = "Yörük" };
            var riza = new Sanatci { Ad = "Rıza", Soyad = "Demir" };
            var denizSergisi = new Sergi { Ad = "Deniz", Merkez = kordon };
            var urlaSergisi = new Sergi { Ad = "Bağlar", Merkez = urla };

            return new List<Eser>
            {
                new Eser { Ad = "Liman Işıkları", Yil = 1894, Teknik = "Tuval üzerine yağlıboya", Sanatci = halil,
                           Aciklama = "Akşam saatlerinde deniz ve liman.", Durum = EserDurumu.Sergide, Sergiler = { denizSergisi } },
                new Eser { Ad = "Fener", Yil = 1890, Teknik = "Kağıt üzerine suluboya", Sanatci = riza,
                           Durum = EserDurumu.Sergide, Sergiler = { denizSergisi } },
                new Eser { Ad = "Bağ Bozumu", Yil = 1921, Teknik = "Tuval üzerine yağlıboya", Sanatci = riza,
                           Durum = EserDurumu.Sergide, Sergiler = { urlaSergisi } },
                new Eser { Ad = "İsimsiz", Yil = null, Teknik = "Karışık teknik", Sanatci = halil, Durum = EserDurumu.Depoda }
            };
        }

        // ---------------- Sohbet ----------------

        [Fact]
        public void Sohbet_YanitVeOnerilenEtkinliklerOkunur()
        {
            string yanit = """{ "yanit": "Cumartesi için iki seçenek var.", "etkinlikler": [2, 1] }""";

            SohbetYaniti sonuc = SohbetServisi.YanitiCozumle(yanit, OrnekEtkinlikler());

            Assert.Equal("Cumartesi için iki seçenek var.", sonuc.Metin);
            Assert.Equal(new[] { 22, 21 }, sonuc.OnerilenEtkinlikler.Select(e => e.Id));
        }

        [Fact]
        public void Sohbet_ListedeOlmayanVeTekrarEdenEtkinlikNumaralariAtlanir()
        {
            string yanit = """{ "yanit": "Tamam.", "etkinlikler": [9, 1, 1, 0] }""";

            SohbetYaniti sonuc = SohbetServisi.YanitiCozumle(yanit, OrnekEtkinlikler());

            Etkinlik tek = Assert.Single(sonuc.OnerilenEtkinlikler);
            Assert.Equal(21, tek.Id);
        }

        [Theory]
        [InlineData("JSON olmayan bir yanıt")]
        [InlineData("""{ "yanit": "", "etkinlikler": [] }""")]
        public void Sohbet_GecersizYaDaBosYanittaYapayZekaHatasiVerir(string yanit)
        {
            Assert.Throws<YapayZekaException>(() => SohbetServisi.YanitiCozumle(yanit, OrnekEtkinlikler()));
        }

        [Fact]
        public void Sohbet_IstemdeBilgiVeOncekiKonusmaVardir()
        {
            var gecmis = new List<SohbetMesaji>
            {
                new(true, "Cumartesi ne var?"),
                new(false, "Aile Turu var.")
            };

            string istem = SohbetServisi.IstemHazirla("Kaç yer kaldı?", gecmis, OrnekEtkinlikler(),
                                                      new List<Sergi>(), OrnekEserler(), new DateTime(2026, 12, 14, 10, 0, 0));

            Assert.Contains("[1]", istem);
            Assert.Contains("Aile Turu", istem);
            Assert.Contains("Liman Işıkları", istem);
            Assert.Contains("Görevli: Cumartesi ne var?", istem);
            Assert.Contains("SORU: Kaç yer kaldı?", istem);
        }

        [Fact]
        public async Task Sohbet_BosSoruDogrulamaHatasiVerir()
        {
            var servis = new SohbetServisi(new SahteYapayZeka("{}"));

            await Assert.ThrowsAsync<DogrulamaException>(() => servis.SorAsync("   "));
        }

        // ---------------- Doğal dille arama ----------------

        [Fact]
        public void Arama_FiltreJsonuOkunur()
        {
            string yanit = """
                { "merkez": "Kordon", "sanatci": null, "teknik": "", "yilBaslangic": 1801, "yilBitis": 1900,
                  "durum": "Sergide", "anahtarKelimeler": ["deniz", "deniz", " "] }
                """;

            AramaFiltresi f = DogalDilAramaServisi.FiltreyiCozumle(yanit);

            Assert.Equal("Kordon", f.Merkez);
            Assert.Null(f.Sanatci);
            Assert.Null(f.Teknik);                                   // boş metin filtre sayılmaz
            Assert.Equal(1801, f.YilBaslangic);
            Assert.Equal(1900, f.YilBitis);
            Assert.Equal(EserDurumu.Sergide, f.Durum);
            Assert.Equal(new[] { "deniz" }, f.AnahtarKelimeler);     // tekrar ve boşluk temizlenir
        }

        [Fact]
        public void Arama_MerkezVeYilFiltresiUygulanir()
        {
            var f = new AramaFiltresi { Merkez = "kordon", YilBaslangic = 1801, YilBitis = 1900 };

            List<Eser> sonuc = DogalDilAramaServisi.Uygula(f, OrnekEserler());

            Assert.Equal(new[] { "Fener", "Liman Işıkları" }, sonuc.Select(e => e.Ad));   // yıla göre sıralı
        }

        [Fact]
        public void Arama_AnahtarKelimeAciklamadaVeTeknikteAranir()
        {
            var f = new AramaFiltresi { AnahtarKelimeler = { "DENİZ", "suluboya" } };

            List<Eser> sonuc = DogalDilAramaServisi.Uygula(f, OrnekEserler());

            Assert.Equal(2, sonuc.Count);   // "deniz" açıklamada (Liman Işıkları), "suluboya" teknikte (Fener)
        }

        [Fact]
        public void Arama_FiltreEtiketleriOlusur()
        {
            var f = new AramaFiltresi { Merkez = "Kordon", YilBaslangic = 1800, YilBitis = 1899, AnahtarKelimeler = { "deniz" } };

            Assert.Equal(new[] { "Merkez = Kordon", "Yıl 1800–1899", "Konu = deniz" }, f.Etiketler());
            Assert.False(f.BosMu);
            Assert.True(new AramaFiltresi().BosMu);
        }

        [Fact]
        public void Arama_GecersizJsondaYapayZekaHatasiVerir()
        {
            Assert.Throws<YapayZekaException>(() => DogalDilAramaServisi.FiltreyiCozumle("anlamadım"));
        }
    }
}
