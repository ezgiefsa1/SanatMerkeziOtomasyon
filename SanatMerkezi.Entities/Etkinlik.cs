using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities
{
    /// <summary>
    /// ETKİNLİK - Rehberli tur, atölye, söyleşi vb.
    ///
    /// İLİŞKİLER:
    ///   Merkez   1 ── N Etkinlik
    ///   Sergi    1 ── N Etkinlik   (isteğe bağlı: etkinlik bir sergiye bağlı olmayabilir)
    ///   Etkinlik 1 ── N Bilet
    ///
    /// KAPSÜLLEME ÖRNEĞİ:
    /// Kontenjan ve Ucret negatif olamaz. Bu kuralı property'nin içine koyduk;
    /// böylece programın HİÇBİR yerinde negatif kontenjanlı etkinlik oluşamaz.
    /// </summary>
    public class Etkinlik : BaseEntity
    {
        private int _kontenjan;
        private decimal _ucret;

        public string Ad { get; set; }
        public EtkinlikTuru Tur { get; set; } = EtkinlikTuru.RehberliTur;
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1).AddHours(14);
        public int SureDakika { get; set; } = 60;
        public string Aciklama { get; set; }

        public int Kontenjan
        {
            get => _kontenjan;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Kontenjan negatif olamaz.");
                _kontenjan = value;
            }
        }

        /// <summary>Tam bilet fiyatı (taban ücret). İndirimler bilet türüne göre hesaplanır.</summary>
        public decimal Ucret
        {
            get => _ucret;
            set
            {
                if (value < 0)
                    throw new ArgumentException("Ücret negatif olamaz.");
                _ucret = value;
            }
        }

        public int MerkezId { get; set; }
        public Merkez Merkez { get; set; }

        public int? SergiId { get; set; }          // int? => ilişki zorunlu değil
        public Sergi Sergi { get; set; }

        public List<Bilet> Biletler { get; set; } = new List<Bilet>();

        // ---------- Hesaplanan özellikler (veritabanında sütunu yok) ----------
        // NOT: SatilanBilet, Biletler listesi yüklendiğinde doğru sonuç verir
        // (EtkinlikServisi listelerken biletleri de getirir: Include).

        /// <summary>Ekranda gösterilecek Türkçe tür adı.</summary>
        public string TurMetni => Tur switch
        {
            EtkinlikTuru.RehberliTur => "Rehberli tur",
            EtkinlikTuru.Atolye => "Atölye",
            EtkinlikTuru.Soylesi => "Söyleşi",
            EtkinlikTuru.Konser => "Konser",
            EtkinlikTuru.Gosterim => "Gösterim",
            _ => Tur.ToString()
        };

        public int SatilanBilet => Biletler?.Count ?? 0;

        public int KalanYer => Kontenjan - SatilanBilet;

        /// <summary>Ör. "8 / 8" (satılan / kontenjan)</summary>
        public string DolulukMetni => $"{SatilanBilet} / {Kontenjan}";

        public override string ToString() => $"{Tarih:dd.MM.yyyy HH:mm} - {Ad}";
    }
}
