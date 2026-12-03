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
    ///                               "EserSergi" ara tablosunu oluşturur.)
    /// </summary>
    public class Eser : BaseEntity
    {
        public string Ad { get; set; }
        public int? Yil { get; set; }
        public string Teknik { get; set; }          // ör. "Tuval üzerine yağlıboya"
        public string Boyut { get; set; }           // ör. "65 x 81 cm"
        public string Aciklama { get; set; }        // Yapay zekanın ürettiği sergi metni buraya kaydedilir
        public string EnvanterNo { get; set; }

        /// <summary>Yabancı anahtar (Foreign Key) -> Sanatci tablosunun Id'si.</summary>
        public int SanatciId { get; set; }
        public Sanatci Sanatci { get; set; }

        /// <summary>Çoka-çok ilişkinin bu taraftaki gezinme özelliği.</summary>
        public List<Sergi> Sergiler { get; set; } = new List<Sergi>();

        public override string ToString() => Ad;
    }
}
