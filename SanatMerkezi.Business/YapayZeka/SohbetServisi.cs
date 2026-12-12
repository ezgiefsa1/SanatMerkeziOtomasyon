using System.Globalization;
using System.Text;
using System.Text.Json;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;

namespace SanatMerkezi.Business.YapayZeka
{
    /// <summary>Sohbetteki tek bir mesaj.</summary>
    public record SohbetMesaji(bool KullaniciMi, string Metin);

    /// <summary>Asistanın yanıtı: metin ve (varsa) gişede açılabilecek önerilen etkinlikler.</summary>
    public class SohbetYaniti
    {
        public string Metin { get; set; } = "";
        public List<Etkinlik> OnerilenEtkinlikler { get; set; } = new();
    }

    /// <summary>
    /// AI ASİSTAN — SOHBET
    ///
    /// Görevli serbest bir soru sorar ("Bu cumartesi iki çocuklu bir aile geliyor, ne önerirsin?").
    /// Servis:
    ///   1) Veritabanından yaklaşan etkinlikleri, sergileri ve eserleri çeker (EF Core),
    ///   2) bunları numaralı bir "bilgi" bölümü olarak soruyla birlikte yapay zekaya gönderir,
    ///   3) yanıtı JSON olarak alır: { "yanit": "...", "etkinlikler": [3, 5] }.
    /// "etkinlikler" listesindeki numaralar gerçek Etkinlik nesneleriyle eşleştirilir; ekranda her biri için
    /// "Gişede aç" düğmesi çıkar. Listede olmayan numara atlanır (yapay zeka etkinlik uyduramaz).
    ///
    /// Önceki mesajlar da istemle birlikte gönderilir; böylece "peki ikincisi kaçta?" gibi devam soruları anlaşılır.
    /// Ziyaretçilerin kişisel bilgileri yapay zekaya GÖNDERİLMEZ.
    /// </summary>
    public class SohbetServisi
    {
        public const int EnFazlaSoruUzunlugu = 500;
        private const int GecmisMesajSayisi = 8;      // istemi kısa tutmak için son 8 mesaj
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly IYapayZekaServisi _yapayZeka;
        private readonly EtkinlikServisi _etkinlikServisi = new EtkinlikServisi();
        private readonly SergiServisi _sergiServisi = new SergiServisi();
        private readonly EserServisi _eserServisi = new EserServisi();
        private readonly List<SohbetMesaji> _gecmis = new();

        public SohbetServisi() : this(new GeminiServisi())
        {
        }

        public SohbetServisi(IYapayZekaServisi yapayZeka)
        {
            _yapayZeka = yapayZeka;
        }

        public IReadOnlyList<SohbetMesaji> Gecmis => _gecmis;

        public void Temizle() => _gecmis.Clear();

        public async Task<SohbetYaniti> SorAsync(string soru, CancellationToken iptal = default)
        {
            soru = soru?.Trim() ?? "";
            if (soru.Length == 0)
                throw new DogrulamaException("Lütfen bir soru yazın.");
            if (soru.Length > EnFazlaSoruUzunlugu)
                throw new DogrulamaException($"Soru en fazla {EnFazlaSoruUzunlugu} karakter olabilir.");

            // 1) Bilgi: yaklaşan etkinlikler (doluluk için biletleriyle), sergiler, eserler
            List<Etkinlik> tumEtkinlikler = _etkinlikServisi.Listele();
            List<Etkinlik> etkinlikler = tumEtkinlikler
                .Where(e => e.Tarih >= DateTime.Now)
                .OrderBy(e => e.Tarih)
                .Take(40)
                .ToList();
            List<Sergi> sergiler = _sergiServisi.Listele();
            List<Eser> eserler = _eserServisi.KoleksiyonListesi();
            List<Etkinlik> enCokSatanlar = tumEtkinlikler
                .Where(e => e.SatilanBilet > 0)
                .OrderByDescending(e => e.SatilanBilet)
                .Take(5)
                .ToList();

            // 2) İstem ve yapay zeka
            string istem = IstemHazirla(soru, _gecmis.TakeLast(GecmisMesajSayisi).ToList(), etkinlikler, sergiler, eserler,
                                         DateTime.Now, enCokSatanlar);
            string json = await _yapayZeka.MetinUretAsync(istem, jsonYanit: true, iptal: iptal);

            // 3) Yanıtı çözümle, geçmişe ekle
            SohbetYaniti yanit = YanitiCozumle(json, etkinlikler);
            _gecmis.Add(new SohbetMesaji(true, soru));
            _gecmis.Add(new SohbetMesaji(false, yanit.Metin));
            return yanit;
        }

        // ===================================================================
        //  İSTEM (PROMPT)
        // ===================================================================

        public static string IstemHazirla(string soru, IReadOnlyList<SohbetMesaji> gecmis,
                                          IReadOnlyList<Etkinlik> etkinlikler, IReadOnlyList<Sergi> sergiler,
                                          IReadOnlyList<Eser> eserler, DateTime simdi,
                                          IReadOnlyList<Etkinlik>? enCokSatanlar = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Bir sanat merkezinin gişe ve danışma görevlilerine yardım eden bir asistansın.");
            sb.AppendLine($"Bugün: {simdi.ToString("d MMMM yyyy dddd, HH:mm", Tr)}.");
            sb.AppendLine();
            sb.AppendLine("Kurallar:");
            sb.AppendLine("- Sadece aşağıdaki BİLGİ bölümündeki kayıtlara dayanarak Türkçe yanıt ver. Bilgide olmayan bir şey sorulursa bunu kayıtlarda bulamadığını söyle; uydurma.");
            sb.AppendLine("- Kısa ve net ol (en fazla 120 kelime). Etkinlik ve eser adlarını **kalın** yaz, seçenekleri '- ' ile başlayan maddeler halinde ver.");
            sb.AppendLine("- Fiyat kuralları: öğrenci bileti %50 indirimli, müzekart sahipleri ücretsiz, tam bilet etkinlik ücreti kadar.");
            sb.AppendLine("- Yanıtında belirli etkinlikler öneriyorsan numaralarını \"etkinlikler\" listesine yaz (en fazla 3). Öneri yoksa boş liste ver.");
            sb.AppendLine("- Yanıtı SADECE şu JSON biçiminde ver: {\"yanit\":\"...\",\"etkinlikler\":[1,2]}");
            sb.AppendLine();

            sb.AppendLine("BİLGİ");
            sb.AppendLine("Yaklaşan etkinlikler:");
            for (int i = 0; i < etkinlikler.Count; i++)
            {
                Etkinlik e = etkinlikler[i];
                sb.AppendLine($"[{i + 1}] {e.Tarih.ToString("d MMMM dddd HH:mm", Tr)} | {e.Ad} | {e.TurMetni} | {e.Merkez?.Ad} | " +
                              $"{e.Ucret:0} TL | {e.SureDakika} dk | {e.SatilanBilet}/{e.Kontenjan} dolu, kalan {e.KalanYer} yer");
            }

            if (enCokSatanlar is { Count: > 0 })
            {
                sb.AppendLine("En çok bilet satılan etkinlikler (geçmiş dahil, numarasızdır; öneri listesine yazılmaz):");
                foreach (Etkinlik e in enCokSatanlar)
                    sb.AppendLine($"- {e.Ad} | {e.Tarih.ToString("d MMMM yyyy", Tr)} | {e.Merkez?.Ad} | {e.SatilanBilet} bilet");
            }

            sb.AppendLine("Sergiler:");
            foreach (Sergi s in sergiler)
                sb.AppendLine($"- {s.Ad} | {s.Merkez?.Ad} | {s.TarihAraligi} | {(s.AktifMi ? "açık" : "kapalı")}");

            sb.AppendLine("Eserler:");
            foreach (Eser e in eserler)
                sb.AppendLine($"- {e.Ad} | {e.Sanatci?.AdSoyad} | {(e.Yil?.ToString() ?? "yıl bilinmiyor")} | {e.Teknik} | {e.DurumMetni} | {e.SergiBilgisi}");

            if (gecmis.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("ÖNCEKİ KONUŞMA");
                foreach (SohbetMesaji m in gecmis)
                    sb.AppendLine($"{(m.KullaniciMi ? "Görevli" : "Asistan")}: {m.Metin}");
            }

            sb.AppendLine();
            sb.AppendLine($"SORU: {soru}");
            return sb.ToString();
        }

        // ===================================================================
        //  YANITI ÇÖZÜMLEME
        // ===================================================================

        /// <summary>
        /// JSON yanıtı okur. "yanit" boşsa hata verir; "etkinlikler" numaralarını gerçek etkinliklerle eşler,
        /// listede olmayan ve tekrar eden numaraları atlar, en fazla 3 öneri alır.
        /// </summary>
        public static SohbetYaniti YanitiCozumle(string yanit, IReadOnlyList<Etkinlik> etkinlikler)
        {
            var sonuc = new SohbetYaniti();
            try
            {
                using JsonDocument belge = JsonDocument.Parse(JsonYardimcisi.JsonKismi(yanit));
                JsonElement kok = belge.RootElement;

                if (kok.TryGetProperty("yanit", out JsonElement metin) && metin.ValueKind == JsonValueKind.String)
                    sonuc.Metin = metin.GetString()?.Trim() ?? "";

                if (kok.TryGetProperty("etkinlikler", out JsonElement liste) && liste.ValueKind == JsonValueKind.Array)
                {
                    var kullanilan = new HashSet<int>();
                    foreach (JsonElement oge in liste.EnumerateArray())
                    {
                        if (!oge.TryGetInt32(out int no) || no < 1 || no > etkinlikler.Count || !kullanilan.Add(no))
                            continue;
                        sonuc.OnerilenEtkinlikler.Add(etkinlikler[no - 1]);
                        if (sonuc.OnerilenEtkinlikler.Count == 3)
                            break;
                    }
                }
            }
            catch (JsonException ex)
            {
                throw new YapayZekaException("Yapay zekanın yanıtı okunamadı. Tekrar deneyin.", ex);
            }

            if (sonuc.Metin.Length == 0)
                throw new YapayZekaException("Yapay zeka boş bir yanıt döndürdü. Tekrar deneyin.");

            return sonuc;
        }
    }

    /// <summary>Yapay zeka servislerinin ortak küçük yardımcısı.</summary>
    internal static class JsonYardimcisi
    {
        /// <summary>Yanıt ```json ... ``` içinde ya da başında/sonunda açıklamayla gelse bile sadece { ... } kısmını alır.</summary>
        public static string JsonKismi(string yanit)
        {
            int bas = yanit.IndexOf('{');
            int son = yanit.LastIndexOf('}');
            return bas >= 0 && son > bas ? yanit.Substring(bas, son - bas + 1) : yanit;
        }
    }
}
