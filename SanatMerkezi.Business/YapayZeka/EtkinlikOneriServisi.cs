using System.Globalization;
using System.Text;
using System.Text.Json;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Business.YapayZeka
{
    /// <summary>Yapay zekanın önerdiği tek bir etkinlik ve gerekçesi.</summary>
    public class EtkinlikOnerisi
    {
        public int Sira { get; set; }
        public Etkinlik Etkinlik { get; set; } = null!;
        public string Neden { get; set; } = "";

        /// <summary>Bu ziyaretçinin ödeyeceği fiyat (öğrenci/müzekart indirimi uygulanmış).</summary>
        public decimal ZiyaretciFiyati { get; set; }
        public string BiletTuruMetni { get; set; } = "";

        // Tabloda göstermek için kısayollar
        public DateTime Tarih => Etkinlik.Tarih;
        public string EtkinlikAdi => Etkinlik.Ad;
        public string Tur => Etkinlik.TurMetni;
        public string MerkezAdi => Etkinlik.Merkez?.Ad ?? "";
        public int KalanYer => Etkinlik.KalanYer;
    }

    /// <summary>AI Asistan'ın bir ziyaretçi için verdiği yanıtın tamamı.</summary>
    public class OneriSonucu
    {
        public List<EtkinlikOnerisi> Oneriler { get; set; } = new();
        public string GenelYorum { get; set; } = "";
    }

    /// <summary>
    /// AI ASİSTAN - KİŞİYE ÖZEL ETKİNLİK ÖNERİSİ
    ///
    /// Gişe görevlisi bir ziyaretçi seçer; servis:
    ///   1) Ziyaretçinin profilini (öğrenci, müzekart, bülten) ve daha önce bilet aldığı etkinlikleri,
    ///   2) Önümüzdeki günlerde yeri olan etkinlikleri
    /// yapay zekaya gönderir ve "bu kişiye en uygun 3 etkinliği gerekçesiyle seç" der.
    ///
    /// Yapay zekadan yanıtı JSON biçiminde istiyoruz:
    ///     { "oneriler": [ { "no": 3, "neden": "..." }, ... ], "genelYorum": "..." }
    /// Böylece yanıtı program okuyabiliyor: "no" ile etkinliği buluyor, tabloda gösteriyor.
    ///
    /// ÖNEMLİ: Yapay zeka sadece bizim verdiğimiz numaralardan seçebilir. Geçersiz ya da listede
    /// olmayan bir numara dönerse o öneri atlanır; olmayan bir etkinliği "uydurması" mümkün değil.
    /// </summary>
    public class EtkinlikOneriServisi
    {
        public const int EnFazlaOneri = 3;
        private const int EnFazlaAday = 25;           // istemi kısa tutmak için en yakın 25 etkinlik

        private readonly IYapayZekaServisi _yapayZeka;
        private readonly EtkinlikServisi _etkinlikServisi = new EtkinlikServisi();
        private readonly BiletServisi _biletServisi = new BiletServisi();

        public EtkinlikOneriServisi() : this(new GeminiServisi())
        {
        }

        public EtkinlikOneriServisi(IYapayZekaServisi yapayZeka)
        {
            _yapayZeka = yapayZeka;
        }

        public string SaglayiciAdi => _yapayZeka.SaglayiciAdi;

        /// <summary>Ziyaretçinin geçmiş biletleri (ekranda "daha önce katıldıkları" listesi için).</summary>
        public List<Bilet> Gecmis(Ziyaretci ziyaretci) => _biletServisi.ZiyaretciBiletleri(ziyaretci.Id);

        /// <summary>Önerilebilecek etkinlikler: gelecekte, yeri olan, ziyaretçinin zaten bileti olmayan.</summary>
        public List<Etkinlik> Adaylar(Ziyaretci ziyaretci, List<Bilet> gecmis)
        {
            var biletliEtkinlikler = gecmis.Select(b => b.EtkinlikId).ToHashSet();

            return _etkinlikServisi.Listele()
                .Where(e => e.Tarih > DateTime.Now && e.KalanYer > 0 && !biletliEtkinlikler.Contains(e.Id))
                .OrderBy(e => e.Tarih)
                .Take(EnFazlaAday)
                .ToList();
        }

        public async Task<OneriSonucu> OneriAlAsync(Ziyaretci ziyaretci, CancellationToken iptal = default)
        {
            List<Bilet> gecmis = Gecmis(ziyaretci);
            List<Etkinlik> adaylar = Adaylar(ziyaretci, gecmis);

            if (adaylar.Count == 0)
                throw new SanatMerkeziException("Önümüzdeki günlerde bu ziyaretçiye önerilebilecek, boş yeri olan bir etkinlik yok.");

            string istem = IstemHazirla(ziyaretci, gecmis, adaylar);
            string yanit = await _yapayZeka.MetinUretAsync(istem, jsonYanit: true, iptal: iptal);

            OneriSonucu sonuc = YanitiCozumle(yanit, adaylar);
            foreach (EtkinlikOnerisi oneri in sonuc.Oneriler)
                FiyatiHesapla(oneri, ziyaretci);

            return sonuc;
        }

        // ===================================================================
        //  İSTEM (PROMPT)
        // ===================================================================

        public static string IstemHazirla(Ziyaretci ziyaretci, List<Bilet> gecmis, List<Etkinlik> adaylar)
        {
            var tr = new CultureInfo("tr-TR");
            var sb = new StringBuilder();

            sb.AppendLine("Bir sanat merkezinin gişesinde çalışan yardımsever bir danışmansın.");
            sb.AppendLine($"Aşağıdaki ziyaretçiye, ADAY ETKİNLİKLER listesinden en uygun en fazla {EnFazlaOneri} etkinliği öner.");
            sb.AppendLine();
            sb.AppendLine("Kurallar:");
            sb.AppendLine("- Sadece listedeki etkinliklerden seç; her birini köşeli parantezdeki numarasıyla belirt.");
            sb.AppendLine("- Ziyaretçinin geçmişte katıldığı etkinlik türlerini ve ilgi alanlarını dikkate al; ama tamamen aynısını değil, benzer ya da tamamlayıcı etkinlikleri tercih et.");
            sb.AppendLine("- Geçmişi yoksa farklı türlerden, başlangıç için uygun etkinlikler seç.");
            sb.AppendLine("- Öğrenciyse uygun fiyatlı etkinlikler ve atölyeler artı puandır.");
            sb.AppendLine("- Her öneri için ziyaretçiye söylenebilecek, Türkçe, tek cümlelik (en fazla 25 kelime) bir gerekçe yaz.");
            sb.AppendLine("- Ayrıca gişe görevlisi için 1-2 cümlelik genel bir yorum yaz.");
            sb.AppendLine("- Yanıtı SADECE şu JSON biçiminde ver:");
            sb.AppendLine("  {\"oneriler\":[{\"no\":1,\"neden\":\"...\"}],\"genelYorum\":\"...\"}");
            sb.AppendLine();

            sb.AppendLine("ZİYARETÇİ:");
            sb.AppendLine($"- Öğrenci: {(ziyaretci.OgrenciMi ? "evet" : "hayır")}");
            sb.AppendLine($"- Müzekart: {(ziyaretci.MuzeKartVarMi ? "var" : "yok")}");
            sb.AppendLine($"- Bülten abonesi: {(ziyaretci.BultenAbonesi ? "evet" : "hayır")}");
            // Kişisel veri: ad, telefon, e-posta yapay zekaya GÖNDERİLMİYOR (öneri için gerekmiyor).

            sb.AppendLine();
            sb.AppendLine("DAHA ÖNCE BİLET ALDIĞI ETKİNLİKLER:");
            if (gecmis.Count == 0)
                sb.AppendLine("- (yok, ilk kez geliyor)");
            foreach (Bilet b in gecmis.Take(15))
                sb.AppendLine($"- {b.Etkinlik.Ad} ({b.Etkinlik.TurMetni}, {b.Etkinlik.Merkez?.Ad}, {b.Etkinlik.Tarih.ToString("dd.MM.yyyy", tr)})");

            sb.AppendLine();
            sb.AppendLine("ADAY ETKİNLİKLER:");
            for (int i = 0; i < adaylar.Count; i++)
            {
                Etkinlik e = adaylar[i];
                string aciklama = Kisalt(e.Aciklama, 140);
                sb.AppendLine($"[{i + 1}] {e.Tarih.ToString("dd.MM.yyyy ddd HH:mm", tr)} | {e.TurMetni} | {e.Ad} | " +
                              $"{e.Merkez?.Ad} | {e.Ucret:0} TL | {e.SureDakika} dk | kalan {e.KalanYer} yer" +
                              (aciklama.Length > 0 ? $" | {aciklama}" : ""));
            }

            return sb.ToString();
        }

        private static string Kisalt(string? metin, int uzunluk)
        {
            if (string.IsNullOrWhiteSpace(metin))
                return "";
            metin = metin.Replace("\r", " ").Replace("\n", " ").Trim();
            return metin.Length <= uzunluk ? metin : metin[..uzunluk] + "...";
        }

        // ===================================================================
        //  YANITI ÇÖZÜMLEME
        // ===================================================================

        /// <summary>
        /// Yapay zekanın JSON yanıtını okur, numaraları gerçek Etkinlik nesneleriyle eşleştirir.
        /// Geçersiz numaraları ve tekrarları atlar.
        /// </summary>
        public static OneriSonucu YanitiCozumle(string yanit, List<Etkinlik> adaylar)
        {
            string json = JsonKisminiAl(yanit);
            var sonuc = new OneriSonucu();

            try
            {
                using JsonDocument belge = JsonDocument.Parse(json);
                JsonElement kok = belge.RootElement;

                if (kok.TryGetProperty("genelYorum", out JsonElement yorum) && yorum.ValueKind == JsonValueKind.String)
                    sonuc.GenelYorum = yorum.GetString() ?? "";

                if (kok.TryGetProperty("oneriler", out JsonElement liste) && liste.ValueKind == JsonValueKind.Array)
                {
                    var kullanilan = new HashSet<int>();
                    foreach (JsonElement oge in liste.EnumerateArray())
                    {
                        if (!oge.TryGetProperty("no", out JsonElement noEl) || !noEl.TryGetInt32(out int no))
                            continue;
                        if (no < 1 || no > adaylar.Count || !kullanilan.Add(no))
                            continue;      // listede olmayan ya da tekrar eden numara: atla

                        string neden = oge.TryGetProperty("neden", out JsonElement n) ? n.GetString() ?? "" : "";
                        sonuc.Oneriler.Add(new EtkinlikOnerisi
                        {
                            Sira = sonuc.Oneriler.Count + 1,
                            Etkinlik = adaylar[no - 1],
                            Neden = neden.Trim()
                        });

                        if (sonuc.Oneriler.Count == EnFazlaOneri)
                            break;
                    }
                }
            }
            catch (JsonException ex)
            {
                throw new YapayZekaException("Yapay zekanın yanıtı okunamadı. Tekrar deneyin.", ex);
            }

            if (sonuc.Oneriler.Count == 0)
                throw new YapayZekaException("Yapay zeka geçerli bir öneri döndürmedi. Tekrar deneyin.");

            return sonuc;
        }

        /// <summary>Yanıt ```json ... ``` içinde gelse bile sadece { ... } kısmını alır.</summary>
        private static string JsonKisminiAl(string yanit)
        {
            int bas = yanit.IndexOf('{');
            int son = yanit.LastIndexOf('}');
            return bas >= 0 && son > bas ? yanit.Substring(bas, son - bas + 1) : yanit;
        }

        /// <summary>
        /// ÇOK BİÇİMLİLİK burada da: ziyaretçiye uygun bilet nesnesi fabrikadan üretilir,
        /// FiyatHesapla() o türün kuralıyla çalışır.
        /// </summary>
        private static void FiyatiHesapla(EtkinlikOnerisi oneri, Ziyaretci ziyaretci)
        {
            BiletTuru tur = ziyaretci.OgrenciMi ? BiletTuru.Ogrenci
                          : ziyaretci.MuzeKartVarMi ? BiletTuru.MuzeKart
                          : BiletTuru.Tam;

            Bilet bilet = BiletFabrikasi.Olustur(tur);
            oneri.ZiyaretciFiyati = bilet.FiyatHesapla(oneri.Etkinlik.Ucret);
            oneri.BiletTuruMetni = bilet.TurAdi;
        }
    }
}
