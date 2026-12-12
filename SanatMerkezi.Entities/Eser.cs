using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities
{
    /// <summary>
    /// ESER - Koleksiyondaki sanat eseri.
    ///
    /// İLİŞKİLER:
    ///   Sanatci 1 ── N Eser        (SanatciId yabancı anahtar / foreign key)
    ///   Eser    N ── N Sergi       (ÇOKA-ÇOK: bir eser birçok sergide,
    ///                               bir sergide birçok eser olabilir.
    ///                               EF Core bunun için otomatik olarak
    ///                               "SergiEserleri" ara tablosunu oluşturur.)
    /// </summary>
    public class Eser : BaseEntity
    {
        public string Ad { get; set; }
        public int? Yil { get; set; }
        public string Teknik { get; set; }          // ör. "Tuval üzerine yağlıboya"
        public string Boyut { get; set; }           // ör. "65 x 81 cm"
        public string Aciklama { get; set; }        // Yapay zekanın ürettiği sergi metni buraya kaydedilir
        public string EnvanterNo { get; set; }

        /// <summary>Sergide, depoda, restorasyonda ya da ödünç verilmiş.</summary>
        public EserDurumu Durum { get; set; } = EserDurumu.Depoda;

        /// <summary>
        /// Eserin görseli. Resim dosyasının baytları doğrudan veritabanında saklanır
        /// (SQL Server'da varbinary(max) sütunu). Böylece uygulama başka bir bilgisayara
        /// taşındığında resimler kaybolmaz. Boş (null) olabilir.
        /// </summary>
        public byte[] Gorsel { get; set; }

        /// <summary>Yabancı anahtar (Foreign Key) -> Sanatci tablosunun Id'si.</summary>
        public int SanatciId { get; set; }
        public Sanatci Sanatci { get; set; }

        /// <summary>Çoka-çok ilişkinin bu taraftaki gezinme özelliği.</summary>
        public List<Sergi> Sergiler { get; set; } = new List<Sergi>();

        /// <summary>Ekranda gösterilecek Türkçe durum metni (veritabanında sütunu yok).</summary>
        public string DurumMetni => Durum switch
        {
            EserDurumu.Sergide => "Sergide",
            EserDurumu.Restorasyonda => "Restorasyonda",
            EserDurumu.OduncVerildi => "Ödünç verildi",
            _ => "Depoda"
        };

        /// <summary>
        /// Eserin yapıldığı yüzyıl: 1865 -> "19. yüzyıl", 1912 -> "20. yüzyıl".
        /// Koleksiyon ekranındaki "Dönem" filtresi için. Sadece getter'ı olduğu için veritabanına eklenmez.
        /// </summary>
        public string Donem => Yil.HasValue ? $"{(Yil.Value - 1) / 100 + 1}. yüzyıl" : "Bilinmiyor";

        /// <summary>
        /// Eserin yer aldığı sergiler ve merkezleri: "Lumina: Renk ve Işık Sanatı · Mistral Sanat Merkezi".
        /// Sergiler (ve sergilerin merkezleri) birlikte yüklendiyse dolu gelir.
        /// </summary>
        public string SergiBilgisi => Sergiler == null || Sergiler.Count == 0
            ? "Herhangi bir sergide değil"
            : string.Join(", ", Sergiler.Select(s => s.Merkez != null ? $"{s.Ad} · {s.Merkez.Ad}" : s.Ad));

        public override string ToString() => Ad;
    }
}
