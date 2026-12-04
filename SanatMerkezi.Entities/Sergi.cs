using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities
{
    /// <summary>
    /// SERGİ - Bir merkezde belirli tarihler arasında açık olan sergi.
    ///
    /// İLİŞKİLER:
    ///   Merkez 1 ── N Sergi
    ///   Sergi  N ── N Eser  (çoka-çok)
    ///
    /// KALICI SERGİ: Bazı sergilerin bitiş tarihi yoktur
    /// (ör. "Anadolu Halıları" koleksiyon sergisi). Bu yüzden BitisTarihi
    /// "DateTime?" yani boş (null) olabilir. Boşsa sergi kalıcı kabul edilir.
    /// </summary>
    public class Sergi : BaseEntity
    {
        public string Ad { get; set; }
        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
        public DateTime? BitisTarihi { get; set; } = DateTime.Today.AddMonths(3);
        public string Aciklama { get; set; }

        public int MerkezId { get; set; }
        public Merkez Merkez { get; set; }

        public List<Eser> Eserler { get; set; } = new List<Eser>();

        /// <summary>Bitiş tarihi girilmemişse sergi kalıcıdır.</summary>
        public bool KaliciMi => !BitisTarihi.HasValue;

        /// <summary>
        /// İş kuralı içeren hesaplanan özellik:
        /// Sergi başlamışsa ve (kalıcıysa ya da bitiş tarihi geçmemişse) "aktif"tir.
        /// Veritabanında saklanmaz (sadece getter'ı olan property'leri
        /// EF Core tabloya eklemez).
        /// </summary>
        public bool AktifMi =>
            DateTime.Today >= BaslangicTarihi.Date &&
            (KaliciMi || DateTime.Today <= BitisTarihi.Value.Date);

        /// <summary>Grid'de gösterilecek tarih metni: "26.09.2026 - 14.02.2027" ya da "Kalıcı sergi".</summary>
        public string TarihAraligi => KaliciMi
            ? "Kalıcı sergi"
            : $"{BaslangicTarihi:dd.MM.yyyy} - {BitisTarihi:dd.MM.yyyy}";

        public override string ToString() => Ad;
    }
}
