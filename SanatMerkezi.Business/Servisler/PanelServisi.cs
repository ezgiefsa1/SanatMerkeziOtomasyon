using Microsoft.EntityFrameworkCore;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>Grafiklerde bir dilim / bir çubuk: ad ve değer.</summary>
    public class KategoriDegeri
    {
        public string Ad { get; set; } = "";
        public decimal Deger { get; set; }
    }

    /// <summary>Günlük satış grafiğinde bir gün.</summary>
    public class GunlukSatis
    {
        public DateTime Gun { get; set; }
        public int Adet { get; set; }
        public decimal Ciro { get; set; }
        public string GunMetni => Gun.ToString("dd.MM");
    }

    /// <summary>Ana Panel'de gösterilen her şey, tek nesnede.</summary>
    public class PanelOzeti
    {
        public const int SatisGunSayisi = 30;       // özet kutuları, pasta ve merkez grafikleri: son 30 gün
        public const int GrafikGunSayisi = 14;      // günlük satış grafiği: son 14 gün

        // Özet kutuları
        public int MerkezSayisi { get; set; }
        public int EserSayisi { get; set; }
        public int AcikSergiSayisi { get; set; }
        public int YaklasanEtkinlikSayisi { get; set; }
        public int SonDonemBilet { get; set; }
        public decimal SonDonemCiro { get; set; }

        // Grafikler
        public List<GunlukSatis> GunlukSatislar { get; set; } = new();
        public List<KategoriDegeri> BiletTurleri { get; set; } = new();
        public List<KategoriDegeri> MerkezCirolari { get; set; } = new();

        // Liste
        public List<Etkinlik> YaklasanEtkinlikler { get; set; } = new();
    }

    /// <summary>
    /// ANA PANEL SERVİSİ
    ///
    /// Panelin bütün verisini TEK bir veritabanı bağlantısıyla hazırlar ve tek nesnede (PanelOzeti) döndürür.
    /// Form sadece bu nesneyi alıp grafiklere ve kutulara dağıtır; hiçbir hesap yapmaz (katman ayrımı).
    ///
    /// Hesaplar LINQ ile: GroupBy (güne, türe, merkeze göre), Sum, Count.
    /// </summary>
    public class PanelServisi
    {
        public PanelOzeti Hazirla()
        {
            using var context = new SanatMerkeziContext();
            DateTime simdi = DateTime.Now;
            DateTime donemBasi = DateTime.Today.AddDays(-(PanelOzeti.SatisGunSayisi - 1));

            var ozet = new PanelOzeti
            {
                MerkezSayisi = context.Merkezler.Count(),
                EserSayisi = context.Eserler.Count()
            };

            // AktifMi hesaplanan bir özellik (veritabanında sütun yok); bu yüzden sergiler belleğe alınıp sayılıyor.
            ozet.AcikSergiSayisi = context.Sergiler.AsNoTracking().ToList().Count(s => s.AktifMi);

            // Son 30 günün satışları
            List<Bilet> biletler = context.Biletler.AsNoTracking()
                .Include(b => b.Etkinlik).ThenInclude(e => e.Merkez)
                .Where(b => b.SatisTarihi >= donemBasi)
                .ToList();

            ozet.SonDonemBilet = biletler.Count;
            ozet.SonDonemCiro = biletler.Sum(b => b.Fiyat);

            // Günlük satış: son 14 günün HER günü listede olsun (satış olmayan gün 0)
            var gunlereGore = biletler
                .GroupBy(b => b.SatisTarihi.Date)
                .ToDictionary(g => g.Key, g => (Adet: g.Count(), Ciro: g.Sum(b => b.Fiyat)));

            for (int i = PanelOzeti.GrafikGunSayisi - 1; i >= 0; i--)
            {
                DateTime gun = DateTime.Today.AddDays(-i);
                gunlereGore.TryGetValue(gun, out var deger);
                ozet.GunlukSatislar.Add(new GunlukSatis { Gun = gun, Adet = deger.Adet, Ciro = deger.Ciro });
            }

            // Bilet türü dağılımı: TurAdi her alt sınıfta farklı ("Tam", "Öğrenci", "Müzekart") -> çok biçimlilik
            ozet.BiletTurleri = biletler
                .GroupBy(b => b.TurAdi)
                .Select(g => new KategoriDegeri { Ad = g.Key, Deger = g.Count() })
                .OrderByDescending(k => k.Deger)
                .ToList();

            // Merkezlere göre ciro
            ozet.MerkezCirolari = biletler
                .GroupBy(b => b.Etkinlik.Merkez?.Ad ?? "-")
                .Select(g => new KategoriDegeri { Ad = g.Key, Deger = g.Sum(b => b.Fiyat) })
                .OrderBy(k => k.Deger)              // yatay çubukta en büyük en üstte görünsün
                .ToList();

            // Yaklaşan etkinlikler (doluluk için biletleriyle birlikte)
            List<Etkinlik> yaklasan = context.Etkinlikler.AsNoTracking()
                .Include(e => e.Merkez)
                .Include(e => e.Biletler)
                .Where(e => e.Tarih >= simdi)
                .OrderBy(e => e.Tarih)
                .ToList();

            ozet.YaklasanEtkinlikSayisi = yaklasan.Count;
            ozet.YaklasanEtkinlikler = yaklasan.Take(8).ToList();

            return ozet;
        }
    }
}
