using Microsoft.EntityFrameworkCore;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities.Biletler;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>Satış raporunda bir satır: bir etkinliğin seçilen tarih aralığındaki satışları.</summary>
    public class EtkinlikSatisOzeti
    {
        public string Merkez { get; set; } = "";
        public string Etkinlik { get; set; } = "";
        public string Tur { get; set; } = "";
        public DateTime Tarih { get; set; }
        public int Kontenjan { get; set; }

        public int TamAdet { get; set; }
        public int OgrenciAdet { get; set; }
        public int MuzeKartAdet { get; set; }
        public decimal Ciro { get; set; }

        public int ToplamBilet => TamAdet + OgrenciAdet + MuzeKartAdet;

        /// <summary>Doluluk oranı 0-1 arası (tabloda % olarak gösterilir).</summary>
        public decimal Doluluk => Kontenjan == 0 ? 0 : (decimal)ToplamBilet / Kontenjan;
    }

    /// <summary>
    /// RAPOR SERVİSİ - Satış raporu verisini hazırlar.
    ///
    /// Seçilen tarih aralığında satılan biletleri etkinliğe göre gruplar (LINQ GroupBy) ve
    /// her etkinlik için bilet türlerine göre adet ile toplam ciroyu hesaplar.
    /// Ekran (SatisRaporuForm) bu listeyi tabloda gösterir, Excel/PDF'e aktarır.
    /// </summary>
    public class RaporServisi
    {
        public List<EtkinlikSatisOzeti> SatisOzeti(DateTime baslangic, DateTime bitis)
        {
            if (bitis.Date < baslangic.Date)
                throw new DogrulamaException("Bitiş tarihi başlangıç tarihinden önce olamaz.");

            DateTime son = bitis.Date.AddDays(1);      // bitiş gününün tamamı dahil

            using var context = new SanatMerkeziContext();
            List<Bilet> biletler = context.Biletler.AsNoTracking()
                .Include(b => b.Etkinlik).ThenInclude(e => e.Merkez)
                .Where(b => b.SatisTarihi >= baslangic.Date && b.SatisTarihi < son)
                .ToList();

            // Bellekte gruplama. "b is OgrenciBilet" ile tür ayrımı: kalıtım hiyerarşisi (TPH) burada da işe yarıyor.
            return biletler
                .GroupBy(b => b.EtkinlikId)
                .Select(g =>
                {
                    var etkinlik = g.First().Etkinlik;
                    return new EtkinlikSatisOzeti
                    {
                        Merkez = etkinlik.Merkez?.Ad ?? "",
                        Etkinlik = etkinlik.Ad,
                        Tur = etkinlik.TurMetni,
                        Tarih = etkinlik.Tarih,
                        Kontenjan = etkinlik.Kontenjan,
                        TamAdet = g.Count(b => b is TamBilet),
                        OgrenciAdet = g.Count(b => b is OgrenciBilet),
                        MuzeKartAdet = g.Count(b => b is MuzeKartBilet),
                        Ciro = g.Sum(b => b.Fiyat)
                    };
                })
                .OrderBy(o => o.Merkez)
                .ThenBy(o => o.Tarih)
                .ToList();
        }
    }
}
