using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities
{
    /// <summary>
    /// MERKEZ - Kurumun şubeleri (ör. Merkez Kordon, Merkez Bornova).
    ///
    /// İLİŞKİLER:
    ///   Merkez 1 ── N Sergi     (bir merkezde birçok sergi açılır)
    ///   Merkez 1 ── N Etkinlik  (bir merkezde birçok etkinlik yapılır)
    /// </summary>
    public class Merkez : BaseEntity
    {
        public string Ad { get; set; }
        public string Adres { get; set; }
        public string Telefon { get; set; }
        public string CalismaSaatleri { get; set; }

        public List<Sergi> Sergiler { get; set; } = new List<Sergi>();
        public List<Etkinlik> Etkinlikler { get; set; } = new List<Etkinlik>();

        // ComboBox / LookUpEdit içinde nesne gösterilirken bu metin görünür.
        public override string ToString() => Ad;
    }
}
