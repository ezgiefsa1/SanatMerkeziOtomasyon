using System.Text.Json;

namespace SanatMerkezi.DataAccess.Context
{
    /// <summary>
    /// UYGULAMA AYARLARI (appsettings.json)
    ///
    /// FÖY KURALI: "Kod içinde parola, API anahtarı veya bağlantı dizesi paylaşmayın;
    /// bunları repoya yüklemeyin."
    ///
    /// Bu yüzden bağlantı cümlesi ve (ileride) yapay zeka API anahtarı kodda DEĞİL,
    /// çözüm klasöründeki "appsettings.json" dosyasında durur:
    ///
    ///     {
    ///       "ConnectionStrings": { "SanatMerkezi": "Server=...;Database=..." },
    ///       "YapayZeka": { "ApiAnahtari": "..." }
    ///     }
    ///
    ///  - appsettings.json          -> .gitignore'da, GitHub'a GİTMEZ (gerçek değerler)
    ///  - appsettings.example.json  -> GitHub'da, değerleri boş ŞABLON
    ///
    /// Projeyi indiren kişi şablonu kopyalayıp kendi değerlerini yazar.
    ///
    /// DOSYA NASIL BULUNUR?
    /// Programın çalıştığı klasörden (ör. bin\Debug\net10.0) başlayıp üst klasörlere
    /// doğru çıkarak appsettings.json aranır. Böylece hem Visual Studio'dan çalıştırırken
    /// hem de Update-Database komutunda çözüm klasöründeki dosya bulunur.
    /// </summary>
    public static class UygulamaAyarlari
    {
        public const string DosyaAdi = "appsettings.json";

        /// <summary>
        /// Ayar dosyasından bir değer okur. Örn: Oku("ConnectionStrings", "SanatMerkezi")
        /// Dosya ya da değer yoksa null döner.
        /// </summary>
        public static string? Oku(string bolum, string anahtar)
        {
            string? yol = DosyayiBul();
            if (yol == null)
                return null;

            var secenekler = new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,   // dosyada // yorum satırı olabilir
                AllowTrailingCommas = true
            };

            using JsonDocument belge = JsonDocument.Parse(File.ReadAllText(yol), secenekler);

            if (belge.RootElement.TryGetProperty(bolum, out JsonElement bolumElemani) &&
                bolumElemani.TryGetProperty(anahtar, out JsonElement deger) &&
                deger.ValueKind == JsonValueKind.String)
            {
                return deger.GetString();
            }

            return null;
        }

        /// <summary>appsettings.json dosyasının tam yolunu bulur; bulamazsa null döner.</summary>
        public static string? DosyayiBul()
        {
            foreach (string baslangic in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                DirectoryInfo? klasor = new DirectoryInfo(baslangic);
                while (klasor != null)
                {
                    string aday = Path.Combine(klasor.FullName, DosyaAdi);
                    if (File.Exists(aday))
                        return aday;
                    klasor = klasor.Parent;     // bir üst klasöre çık
                }
            }
            return null;
        }
    }

    /// <summary>
    /// VERİTABANI BAĞLANTI AYARI
    ///
    /// Bağlantı cümlesi ilk ihtiyaç duyulduğunda appsettings.json'dan okunur
    /// ve bir kez okunduktan sonra bellekte tutulur ("??=" operatörü: boşsa ata).
    /// Dosya ya da değer yoksa kullanıcıya ne yapması gerektiğini söyleyen bir hata verilir.
    /// </summary>
    public static class VeritabaniAyarlari
    {
        private static string? _baglantiCumlesi;

        public static string BaglantiCumlesi
        {
            get => _baglantiCumlesi ??= AyarDosyasindanOku();
            set => _baglantiCumlesi = value;
        }

        private static string AyarDosyasindanOku()
        {
            string? deger = UygulamaAyarlari.Oku("ConnectionStrings", "SanatMerkezi");

            if (string.IsNullOrWhiteSpace(deger))
            {
                throw new InvalidOperationException(
                    "Veritabanı bağlantı cümlesi bulunamadı. Çözüm klasöründeki " +
                    "appsettings.example.json dosyasını appsettings.json adıyla kopyalayıp " +
                    "\"ConnectionStrings:SanatMerkezi\" değerini doldurun.");
            }

            return deger;
        }
    }
}
