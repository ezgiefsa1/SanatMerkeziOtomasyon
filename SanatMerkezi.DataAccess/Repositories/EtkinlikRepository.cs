using Microsoft.EntityFrameworkCore;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities;

namespace SanatMerkezi.DataAccess.Repositories
{
    /// <summary>
    /// ETKİNLİĞE ÖZEL REPOSITORY ARAYÜZÜ
    ///
    /// ARAYÜZ KALITIMI: IRepository&lt;Etkinlik&gt;'teki tüm metotları (ekle, sil...)
    /// devralır ve etkinliklere özel metotlar ekler.
    /// </summary>
    public interface IEtkinlikRepository : IRepository<Etkinlik>
    {
        List<Etkinlik> YaklasanEtkinlikler();
        int SatilanBiletSayisi(int etkinlikId);
        int KalanKontenjan(int etkinlikId);
    }

    /// <summary>
    /// ETKİNLİK REPOSITORY'Sİ
    ///
    /// GENERIC SINIFTAN KALITIM: Repository&lt;Etkinlik&gt;'ten türediği için
    /// Ekle, Sil, Guncelle, TumunuGetir metotlarını YENİDEN YAZMADAN kullanır.
    /// Sadece gişe ekranının ihtiyaç duyduğu özel sorguları ekler.
    ///
    /// Generic repository "her tablo için ortak" işleri yapar,
    /// özel repository ise "sadece bu tabloya ait" işleri yapar.
    /// </summary>
    public class EtkinlikRepository : Repository<Etkinlik>, IEtkinlikRepository
    {
        public EtkinlikRepository(SanatMerkeziContext context) : base(context)
        {
        }

        /// <summary>
        /// Henüz başlamamış etkinlikleri tarih sırasıyla, merkez ve sergi bilgileriyle getirir.
        /// Gişe ekranındaki liste buradan dolacak.
        /// </summary>
        public List<Etkinlik> YaklasanEtkinlikler()
        {
            return Tablo.AsNoTracking()
                        .Include(e => e.Merkez)
                        .Include(e => e.Sergi)
                        .Where(e => e.Tarih >= DateTime.Now)
                        .OrderBy(e => e.Tarih)
                        .ToList();
        }

        /// <summary>Bir etkinlik için kaç bilet satıldığını sayar (SQL: SELECT COUNT(*) ...).</summary>
        public int SatilanBiletSayisi(int etkinlikId)
        {
            return _context.Biletler.Count(b => b.EtkinlikId == etkinlikId);
        }

        /// <summary>Kontenjan - satılan bilet. Bilet satış kuralı (4-5. gün) bunu kullanacak.</summary>
        public int KalanKontenjan(int etkinlikId)
        {
            Etkinlik? etkinlik = IdIleGetir(etkinlikId);
            if (etkinlik == null)
                return 0;

            return etkinlik.Kontenjan - SatilanBiletSayisi(etkinlikId);
        }
    }
}
