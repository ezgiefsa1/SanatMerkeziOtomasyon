using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.YapayZeka;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Tests
{
    /// <summary>
    /// SAHTE (FAKE) YAPAY ZEKA
    ///
    /// IYapayZekaServisi arayüzünü uygulayan, internete hiç çıkmayan bir sınıf.
    /// Verilen sabit yanıtı döndürür ve kendisine gönderilen istemi saklar.
    ///
    /// Bağımlılık enjeksiyonunun faydası burada görünüyor: SergiMetniServisi yapay zekayı yapıcıdan
    /// aldığı için, testte gerçek Gemini yerine bu sahte sınıfı verebiliyoruz. Test ücretsiz, hızlı ve
    /// her seferinde aynı sonucu veriyor.
    /// </summary>
    internal class SahteYapayZeka : IYapayZekaServisi
    {
        private readonly string _yanit;

        public SahteYapayZeka(string yanit) => _yanit = yanit;

        public string? SonIstem { get; private set; }
        public bool? SonJsonIstegi { get; private set; }

        public string SaglayiciAdi => "Sahte yapay zeka (test)";
        public bool HazirMi => true;

        public Task<string> MetinUretAsync(string istem, bool jsonYanit = false, CancellationToken iptal = default)
        {
            SonIstem = istem;
            SonJsonIstegi = jsonYanit;
            return Task.FromResult(_yanit);
        }
    }

    /// <summary>Yapay zeka özelliklerinin testleri (gerçek API çağrılmaz).</summary>
    public class YapayZekaTestleri
    {
        private static List<Etkinlik> OrnekAdaylar() => new()
        {
            new Etkinlik { Id = 11, Ad = "Rehberli Sergi Turu", Kontenjan = 20 },
            new Etkinlik { Id = 12, Ad = "Kışın Renkleri Atölyesi", Kontenjan = 15 },
            new Etkinlik { Id = 13, Ad = "Renk Söyleşileri", Kontenjan = 60 }
        };

        // ---------------- Sergi metni ----------------

        [Fact]
        public async Task SergiMetni_YapayZekaninYanitiniDondururVeIstemdeEserBilgisiVardir()
        {
            var sahte = new SahteYapayZeka("Courbet'nin kış manzarası...");
            var servis = new SergiMetniServisi(sahte);                 // bağımlılık enjeksiyonu
            var eser = new Eser { Ad = "Karda Geyikler", Yil = 1865, Teknik = "Tuval üzerine yağlıboya" };

            string metin = await servis.UretAsync(eser, null);

            Assert.Equal("Courbet'nin kış manzarası...", metin);
            Assert.Contains("Karda Geyikler", sahte.SonIstem);
            Assert.Contains("1865", sahte.SonIstem);
            Assert.False(sahte.SonJsonIstegi);                          // sergi metni düz metin ister
        }

        [Fact]
        public async Task SergiMetni_EserAdiBossaDogrulamaHatasiVerir()
        {
            var servis = new SergiMetniServisi(new SahteYapayZeka("kullanılmayacak"));

            await Assert.ThrowsAsync<DogrulamaException>(() => servis.UretAsync(new Eser { Ad = "" }, null));
        }

        [Fact]
        public void SergiMetni_BosAlanlarIsteGonderilmez()
        {
            string istem = SergiMetniServisi.IstemHazirla(new Eser { Ad = "Vals" }, null);

            Assert.Contains("Eser adı: Vals", istem);
            Assert.DoesNotContain("Yıl:", istem);
            Assert.DoesNotContain("Sanatçı:", istem);
        }

        // ---------------- Etkinlik önerisi: JSON yanıtın çözümlenmesi ----------------

        [Fact]
        public void Oneri_GecerliJsonDogruEtkinliklerleEslesir()
        {
            string yanit = """
                { "oneriler": [ { "no": 2, "neden": "Renklere ilgisi var." },
                                { "no": 1, "neden": "Sergiyi tamamlar." } ],
                  "genelYorum": "Atölyeleri seviyor." }
                """;

            OneriSonucu sonuc = EtkinlikOneriServisi.YanitiCozumle(yanit, OrnekAdaylar());

            Assert.Equal(2, sonuc.Oneriler.Count);
            Assert.Equal(12, sonuc.Oneriler[0].Etkinlik.Id);            // "no": 2 -> listedeki 2. etkinlik
            Assert.Equal("Renklere ilgisi var.", sonuc.Oneriler[0].Neden);
            Assert.Equal(1, sonuc.Oneriler[0].Sira);
            Assert.Equal("Atölyeleri seviyor.", sonuc.GenelYorum);
        }

        [Fact]
        public void Oneri_ListedeOlmayanVeTekrarEdenNumaralarAtlanir()
        {
            // 7 ve 0 listede yok, 3 iki kez geçiyor -> sadece bir tane 3 kalmalı
            string yanit = """{ "oneriler": [ {"no":7,"neden":"a"}, {"no":3,"neden":"b"}, {"no":0,"neden":"c"}, {"no":3,"neden":"d"} ] }""";

            OneriSonucu sonuc = EtkinlikOneriServisi.YanitiCozumle(yanit, OrnekAdaylar());

            EtkinlikOnerisi tek = Assert.Single(sonuc.Oneriler);
            Assert.Equal(13, tek.Etkinlik.Id);
        }

        [Fact]
        public void Oneri_EnFazlaUcOneriAlinir()
        {
            var adaylar = Enumerable.Range(1, 6).Select(i => new Etkinlik { Id = i, Ad = $"E{i}" }).ToList();
            string yanit = """{ "oneriler": [ {"no":1},{"no":2},{"no":3},{"no":4},{"no":5} ] }""";

            OneriSonucu sonuc = EtkinlikOneriServisi.YanitiCozumle(yanit, adaylar);

            Assert.Equal(EtkinlikOneriServisi.EnFazlaOneri, sonuc.Oneriler.Count);
        }

        [Fact]
        public void Oneri_KodBloguIcindekiJsonDaOkunur()
        {
            string yanit = "```json\n{ \"oneriler\": [ { \"no\": 1, \"neden\": \"x\" } ] }\n```";

            OneriSonucu sonuc = EtkinlikOneriServisi.YanitiCozumle(yanit, OrnekAdaylar());

            Assert.Single(sonuc.Oneriler);
        }

        [Theory]
        [InlineData("bu bir JSON değil")]
        [InlineData("""{ "oneriler": [] }""")]
        [InlineData("""{ "oneriler": [ {"no": 99} ] }""")]
        public void Oneri_GecersizYanittaYapayZekaHatasiVerir(string yanit)
        {
            Assert.Throws<YapayZekaException>(() => EtkinlikOneriServisi.YanitiCozumle(yanit, OrnekAdaylar()));
        }

        [Fact]
        public void Oneri_IstemdeKisiselBilgiYoktur()
        {
            var ziyaretci = new Ziyaretci
            {
                Ad = "Elif", Soyad = "Kaya", Telefon = "0532 123 45 67", Email = "elif@ornek.com", OgrenciMi = true
            };

            string istem = EtkinlikOneriServisi.IstemHazirla(ziyaretci, new(), OrnekAdaylar());

            Assert.DoesNotContain("Elif", istem);
            Assert.DoesNotContain("Kaya", istem);
            Assert.DoesNotContain("0532", istem);
            Assert.DoesNotContain("elif@ornek.com", istem);
            Assert.Contains("Öğrenci: evet", istem);
            Assert.Contains("[1]", istem);                              // adaylar numaralı
        }
    }
}
