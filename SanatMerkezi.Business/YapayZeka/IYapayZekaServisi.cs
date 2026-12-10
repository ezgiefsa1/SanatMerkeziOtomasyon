namespace SanatMerkezi.Business.YapayZeka
{
    /// <summary>
    /// YAPAY ZEKA SERVİSİ ARAYÜZÜ (INTERFACE)
    ///
    /// Uygulamanın geri kalanı "hangi yapay zeka kullanılıyor" bilmez; sadece bu arayüzü bilir:
    ///     "Şu istemi (prompt) gönder, üretilen metni ver."
    ///
    /// Bugün bu arayüzü GeminiServisi uyguluyor. Yarın Claude, OpenAI ya da bilgisayarda çalışan
    /// bir model (Ollama) kullanmak istersek, bu arayüzü uygulayan YENİ bir sınıf yazarız;
    /// sergi metni üreten kod (SergiMetniServisi) ve ekranlar hiç değişmez.
    /// (SOLID: Bağımlılığın Tersine Çevrilmesi - üst seviye kod somut sınıfa değil arayüze bağlı)
    /// </summary>
    public interface IYapayZekaServisi
    {
        /// <summary>Ekranda gösterilecek ad, ör. "Google Gemini (gemini-3.8-flash)".</summary>
        string SaglayiciAdi { get; }

        /// <summary>Ayar dosyasında API anahtarı tanımlı mı?</summary>
        bool HazirMi { get; }

        /// <summary>
        /// İstemi yapay zekaya gönderir, üretilen metni döndürür.
        /// async/Task: İstek internet üzerinden birkaç saniye sürer; bu sırada ekran donmasın diye
        /// "asenkron" çalışır. Arayüz, await ile sonucu bekler ama kullanıcı ekranı kullanmaya devam edebilir.
        /// </summary>
        Task<string> MetinUretAsync(string istem, CancellationToken iptal = default);
    }

    /// <summary>Yapay zeka isteği başarısız olduğunda (anahtar yok/yanlış, kota doldu, internet yok...).</summary>
    public class YapayZekaException : Istisnalar.SanatMerkeziException
    {
        public YapayZekaException(string mesaj) : base(mesaj)
        {
        }

        public YapayZekaException(string mesaj, Exception icHata) : base(mesaj, icHata)
        {
        }
    }
}
