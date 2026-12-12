using System.Globalization;
using System.Text;
using System.Text.Json;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Enumlar;

namespace SanatMerkezi.Business.YapayZeka
{
    /// <summary>Yapay zekanın doğal dil sorgusundan çıkardığı filtreler.</summary>
    public class AramaFiltresi
    {
        public string? Merkez { get; set; }
        public string? Sanatci { get; set; }
        public string? Teknik { get; set; }
        public int? YilBaslangic { get; set; }
        public int? YilBitis { get; set; }
        public EserDurumu? Durum { get; set; }
        public List<string> AnahtarKelimeler { get; set; } = new();

        /// <summary>Ekranda filtre "etiketleri" olarak gösterilecek metinler: "Merkez = Urla", "Yıl 1800–1899"...</summary>
        public IEnumerable<string> Etiketler()
        {
            if (Merkez != null) yield return $"Merkez = {Merkez}";
            if (Sanatci != null) yield return $"Sanatçı = {Sanatci}";
            if (Teknik != null) yield return $"Teknik = {Teknik}";
            if (YilBaslangic.HasValue || YilBitis.HasValue)
                yield return $"Yıl {YilBaslangic?.ToString() ?? "…"}–{YilBitis?.ToString() ?? "…"}";
            if (Durum.HasValue) yield return $"Durum = {Durum}";
            foreach (string k in AnahtarKelimeler) yield return $"Konu = {k}";
        }

        public bool BosMu => Merkez == null && Sanatci == null && Teknik == null && !YilBaslangic.HasValue
                             && !YilBitis.HasValue && !Durum.HasValue && AnahtarKelimeler.Count == 0;
    }

    public class AramaSonucu
    {
        public AramaFiltresi Filtre { get; set; } = new();
        public List<Eser> Eserler { get; set; } = new();
    }

    /// <summary>
    /// AI ASİSTAN — DOĞAL DİLLE ESER ARAMA
    ///
    /// "Urla'daki 19. yüzyıl yağlıboya eserler" gibi bir cümle yazılır.
    ///   1) Yapay zeka cümleyi FİLTRELERE çevirir (JSON): merkez, sanatçı, teknik, yıl aralığı, durum, anahtar kelimeler.
    ///      Ona geçerli merkez / sanatçı / teknik adlarının listesini veriyoruz ki var olan adlardan seçsin.
    ///   2) Filtreleri PROGRAM uygular: veritabanından gelen eserler LINQ ile süzülür.
    /// Yani yapay zeka sonuç listesini üretmez, sadece sorguyu anlar; sonuçlar her zaman gerçek kayıtlardır.
    /// </summary>
    public class DogalDilAramaServisi
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly IYapayZekaServisi _yapayZeka;
        private readonly EserServisi _eserServisi = new EserServisi();

        public DogalDilAramaServisi() : this(new GeminiServisi())
        {
        }

        public DogalDilAramaServisi(IYapayZekaServisi yapayZeka)
        {
            _yapayZeka = yapayZeka;
        }

        public async Task<AramaSonucu> AraAsync(string sorgu, CancellationToken iptal = default)
        {
            sorgu = sorgu?.Trim() ?? "";
            if (sorgu.Length == 0)
                throw new DogrulamaException("Aramak için bir cümle yazın (ör. \"Urla'daki 19. yüzyıl eserleri\").");

            List<Eser> eserler = _eserServisi.KoleksiyonListesi();

            string istem = IstemHazirla(sorgu, eserler);
            string json = await _yapayZeka.MetinUretAsync(istem, jsonYanit: true, iptal: iptal);

            AramaFiltresi filtre = FiltreyiCozumle(json);
            return new AramaSonucu { Filtre = filtre, Eserler = Uygula(filtre, eserler) };
        }

        public static string IstemHazirla(string sorgu, IReadOnlyList<Eser> eserler)
        {
            IEnumerable<string> merkezler = eserler.SelectMany(e => e.Sergiler).Select(s => s.Merkez?.Ad).OfType<string>().Distinct();
            IEnumerable<string> sanatcilar = eserler.Select(e => e.Sanatci?.AdSoyad).OfType<string>().Distinct();
            IEnumerable<string> teknikler = eserler.Select(e => e.Teknik).Where(t => !string.IsNullOrWhiteSpace(t)).Distinct();

            var sb = new StringBuilder();
            sb.AppendLine("Bir sanat koleksiyonunda eser araması için kullanıcının cümlesini filtrelere çevir.");
            sb.AppendLine("Sadece cümlede açıkça geçen ya da açıkça kastedilen filtreleri doldur; diğerlerini null bırak.");
            sb.AppendLine("Merkez, sanatçı ve teknik için SADECE aşağıdaki listelerdeki adları kullan (en yakın eşleşen ad).");
            sb.AppendLine("\"19. yüzyıl\" gibi ifadeleri yıl aralığına çevir (1801–1900). Durum: Sergide, Depoda, Restorasyonda veya OduncVerildi.");
            sb.AppendLine("Konu, renk, mevsim gibi diğer sözcükleri anahtarKelimeler listesine yaz (tekil, küçük harf).");
            sb.AppendLine("Yanıtı SADECE şu JSON biçiminde ver:");
            sb.AppendLine("{\"merkez\":null,\"sanatci\":null,\"teknik\":null,\"yilBaslangic\":null,\"yilBitis\":null,\"durum\":null,\"anahtarKelimeler\":[]}");
            sb.AppendLine();
            sb.AppendLine("Merkezler: " + string.Join(", ", merkezler));
            sb.AppendLine("Sanatçılar: " + string.Join(", ", sanatcilar));
            sb.AppendLine("Teknikler: " + string.Join(", ", teknikler));
            sb.AppendLine();
            sb.AppendLine($"CÜMLE: {sorgu}");
            return sb.ToString();
        }

        /// <summary>Yapay zekanın JSON yanıtını filtre nesnesine çevirir. Boş / geçersiz alanlar null kalır.</summary>
        public static AramaFiltresi FiltreyiCozumle(string yanit)
        {
            var filtre = new AramaFiltresi();
            try
            {
                using JsonDocument belge = JsonDocument.Parse(JsonYardimcisi.JsonKismi(yanit));
                JsonElement kok = belge.RootElement;

                filtre.Merkez = Metin(kok, "merkez");
                filtre.Sanatci = Metin(kok, "sanatci");
                filtre.Teknik = Metin(kok, "teknik");
                filtre.YilBaslangic = Sayi(kok, "yilBaslangic");
                filtre.YilBitis = Sayi(kok, "yilBitis");

                string? durum = Metin(kok, "durum");
                if (durum != null && Enum.TryParse(durum.Replace("Ödünç verildi", "OduncVerildi").Replace(" ", ""), true, out EserDurumu d))
                    filtre.Durum = d;

                if (kok.TryGetProperty("anahtarKelimeler", out JsonElement liste) && liste.ValueKind == JsonValueKind.Array)
                    filtre.AnahtarKelimeler = liste.EnumerateArray()
                        .Where(k => k.ValueKind == JsonValueKind.String)
                        .Select(k => k.GetString()!.Trim())
                        .Where(k => k.Length > 0)
                        .Distinct()
                        .Take(5)
                        .ToList();
            }
            catch (JsonException ex)
            {
                throw new YapayZekaException("Yapay zeka aramayı anlayamadı. Cümleyi biraz değiştirip tekrar deneyin.", ex);
            }
            return filtre;
        }

        private static string? Metin(JsonElement kok, string ad)
            => kok.TryGetProperty(ad, out JsonElement e) && e.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(e.GetString())
                ? e.GetString()!.Trim()
                : null;

        private static int? Sayi(JsonElement kok, string ad)
            => kok.TryGetProperty(ad, out JsonElement e) && e.ValueKind == JsonValueKind.Number && e.TryGetInt32(out int s) ? s : null;

        /// <summary>
        /// Filtreleri eserlere uygular (LINQ). Metin karşılaştırmaları Türkçe ve büyük/küçük harf duyarsız.
        /// Anahtar kelimelerden HERHANGİ biri eserin adında, açıklamasında, tekniğinde ya da sanatçısında geçiyorsa eser eşleşir.
        /// </summary>
        public static List<Eser> Uygula(AramaFiltresi f, IEnumerable<Eser> eserler)
        {
            IEnumerable<Eser> sonuc = eserler;

            if (f.Merkez != null)
                sonuc = sonuc.Where(e => e.Sergiler.Any(s => Icerir(s.Merkez?.Ad, f.Merkez)));
            if (f.Sanatci != null)
                sonuc = sonuc.Where(e => Icerir(e.Sanatci?.AdSoyad, f.Sanatci));
            if (f.Teknik != null)
                sonuc = sonuc.Where(e => Icerir(e.Teknik, f.Teknik));
            if (f.YilBaslangic.HasValue)
                sonuc = sonuc.Where(e => e.Yil >= f.YilBaslangic);
            if (f.YilBitis.HasValue)
                sonuc = sonuc.Where(e => e.Yil <= f.YilBitis);
            if (f.Durum.HasValue)
                sonuc = sonuc.Where(e => e.Durum == f.Durum);
            if (f.AnahtarKelimeler.Count > 0)
                sonuc = sonuc.Where(e => f.AnahtarKelimeler.Any(k =>
                    Icerir(e.Ad, k) || Icerir(e.Aciklama, k) || Icerir(e.Teknik, k) || Icerir(e.Sanatci?.AdSoyad, k)));

            return sonuc.OrderBy(e => e.Yil ?? int.MaxValue).ToList();
        }

        private static bool Icerir(string? metin, string aranan)
            => metin != null && Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;
    }
}
