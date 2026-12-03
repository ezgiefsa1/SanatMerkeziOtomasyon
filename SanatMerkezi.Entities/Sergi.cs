using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities
{
    /// <summary>
    /// SERGİ - Bir merkezde belirli tarihler arasında açık olan sergi.
    ///
    /// İLİŞKİLER:
    ///   Merkez 1 ── N Sergi
    ///   Sergi  N ── N Eser  (çoka-çok)
    /// </summary>
    public class Sergi : BaseEntity
    {
        public string Ad { get; set; }
        public DateTime BaslangicTarihi { get; set; } = DateTime.Today;
        public DateTime BitisTarihi { get; set; } = DateTime.Today.AddMonths(3);
        public string Aciklama { get; set; }

        public int MerkezId { get; set; }
        public Merkez Merkez { get; set; }

        public List<Eser> Eserler { get; set; } = new List<Eser>();

        /// <summary>
        /// İş kuralı içeren hesaplanan özellik:
        /// bugün başlangıç ve bitiş tarihleri arasındaysa sergi "aktif"tir.
        /// Veritabanında saklanmaz (getter'ı olan, setter'ı olmayan property'leri
        /// EF Core zaten tabloya eklemez).
        /// </summary>
        public bool AktifMi => DateTime.Today >= BaslangicTarihi.Date && DateTime.Today <= BitisTarihi.Date;

        public override string ToString() => Ad;
    }
}
