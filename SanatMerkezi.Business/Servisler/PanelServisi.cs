using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>Grafikte bir çubuk: ad ve değer (ör. merkez adı ve satılan bilet sayısı).</summary>
    public class KategoriDegeri
    {
        public string Ad { get; set; } = "";
        public decimal Deger { get; set; }
    }

    /// <summary>"Kontenjanı dolmak üzere" listesinde bir satır.</summary>
    public class DolulukSatiri
    {
        public string Ad { get; set; } = "";
        public int Satilan { get; set; }
        public int Kontenjan { get; set; }
        public int Yuzde => Kontenjan == 0 ? 0 : Math.Min(100, Satilan * 100 / Kontenjan);
        public string Metin => $"{Satilan}/{Kontenjan}";
    }

    /// <summary>"Bugünkü etkinlikler" tablosunda bir satır.</summary>
    public class GunlukEtkinlik
    {
        public string Saat { get; set; } = "";
        public string Etkinlik { get; set; } = "";
        public string Tur { get; set; } = "";
        public string Merkez { get; set; } = "";
        public string Doluluk { get; set; } = "";
    }

    /// <summary>Ana Panel'de gösterilen her şey, tek nesnede (tasarım taslağındaki düzen).</summary>
    public class PanelOzeti
    {
        // Karşılama
        public int MerkezSayisi { get; set; }

        // 4 kart (büyük sayı + altında küçük not)
        public int BugunSatilanBilet { get; set; }
        public int DunSatilanBilet { get; set; }
        public int AcikSergi { get; set; }
        public int BuAyBitenSergi { get; set; }
        public int BuHaftaEtkinlik { get; set; }
        public string BuHaftaTurleri { get; set; } = "";     // "3 atölye · 11 rehberli tur"
        public int BuAyBilet { get; set; }
        public decimal BuAyCiro { get; set; }

        // Merkezlere göre bilet satışı (bu ay)
        public string AyAdi { get; set; } = "";
        public List<KategoriDegeri> MerkezSatislari { get; set; } = new();

        // Kontenjanı dolmak üzere
        public List<DolulukSatiri> DolmakUzere { get; set; } = new();

        // Bugünkü etkinlikler (bugün etkinlik yoksa sıradaki etkinlik günü)
        public string EtkinlikGunuBasligi { get; set; } = "";
        public List<GunlukEtkinlik> GununEtkinlikleri { get; set; } = new();
    }

    /// <summary>
    /// ANA PANEL SERVİSİ
    ///
    /// Panelin bütün verisini TEK bir veritabanı bağlantısıyla hazırlar ve tek nesnede (PanelOzeti) döndürür.
    /// Form sadece bu nesneyi alıp kartlara, grafiğe ve tablolara dağıtır; hiçbir hesap yapmaz (katman ayrımı).
    ///
    /// Hesaplar LINQ ile: Where (bugün, bu hafta, bu ay), GroupBy (merkeze, türe göre), Count, Sum, OrderBy.
    /// </summary>
    public class PanelServisi
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public PanelOzeti Hazirla()
        {
            using var context = new SanatMerkeziContext();

            DateTime simdi = DateTime.Now;
            DateTime bugun = DateTime.Today;
            DateTime ayBasi = new DateTime(bugun.Year, bugun.Month, 1);
            DateTime aySonu = ayBasi.AddMonths(1);

            // Haftanın pazartesisi (Türkiye'de hafta pazartesi başlar)
            int pazartesidenBeri = ((int)bugun.DayOfWeek + 6) % 7;
            DateTime haftaBasi = bugun.AddDays(-pazartesidenBeri);
            DateTime haftaSonu = haftaBasi.AddDays(7);

            var ozet = new PanelOzeti
            {
                MerkezSayisi = context.Merkezler.Count(),
                AyAdi = bugun.ToString("MMMM", Tr)
            };

            // ---------------- Bilet kartları ----------------
            // Dün ile bu ayın başından hangisi daha eskiyse oradan itibaren biletleri al (tek sorgu)
            DateTime biletBaslangic = ayBasi < bugun.AddDays(-1) ? ayBasi : bugun.AddDays(-1);
            List<Bilet> sonBiletler = context.Biletler.AsNoTracking()
                .Include(b => b.Etkinlik).ThenInclude(e => e.Merkez)
                .Where(b => b.SatisTarihi >= biletBaslangic)
                .ToList();

            ozet.BugunSatilanBilet = sonBiletler.Count(b => b.SatisTarihi.Date == bugun);
            ozet.DunSatilanBilet = sonBiletler.Count(b => b.SatisTarihi.Date == bugun.AddDays(-1));

            List<Bilet> buAy = sonBiletler.Where(b => b.SatisTarihi >= ayBasi && b.SatisTarihi < aySonu).ToList();
            ozet.BuAyBilet = buAy.Count;
            ozet.BuAyCiro = buAy.Sum(b => b.Fiyat);

            // ---------------- Sergi kartı ----------------
            // AktifMi hesaplanan bir özellik (veritabanında sütun yok); sergiler belleğe alınıp sayılıyor.
            List<Sergi> sergiler = context.Sergiler.AsNoTracking().ToList();
            ozet.AcikSergi = sergiler.Count(s => s.AktifMi);
            ozet.BuAyBitenSergi = sergiler.Count(s => s.AktifMi && s.BitisTarihi.HasValue && s.BitisTarihi.Value < aySonu);

            // ---------------- Etkinlikler ----------------
            List<Etkinlik> etkinlikler = context.Etkinlikler.AsNoTracking()
                .Include(e => e.Merkez)
                .Include(e => e.Biletler)
                .Where(e => e.Tarih >= haftaBasi)
                .OrderBy(e => e.Tarih)
                .ToList();

            List<Etkinlik> buHafta = etkinlikler.Where(e => e.Tarih < haftaSonu).ToList();
            ozet.BuHaftaEtkinlik = buHafta.Count;
            ozet.BuHaftaTurleri = string.Join(" · ", buHafta
                .GroupBy(e => e.TurMetni)
                .OrderByDescending(g => g.Count())
                .Select(g => $"{g.Count()} {g.Key.ToLower(Tr)}"));

            // Kontenjanı dolmak üzere: yaklaşan etkinlikler, en dolu olan en üstte
            ozet.DolmakUzere = etkinlikler
                .Where(e => e.Tarih >= simdi && e.Kontenjan > 0)
                .Select(e => new DolulukSatiri { Ad = KisaAd(e), Satilan = e.SatilanBilet, Kontenjan = e.Kontenjan })
                .OrderByDescending(d => d.Yuzde)
                .ThenBy(d => d.Ad)
                .Take(4)
                .ToList();

            // Bugünkü etkinlikler; bugün yoksa sıradaki etkinlik günü
            DateTime? gun = etkinlikler.Any(e => e.Tarih.Date == bugun)
                ? bugun
                : etkinlikler.Where(e => e.Tarih.Date > bugun).Select(e => (DateTime?)e.Tarih.Date).FirstOrDefault();

            if (gun.HasValue)
            {
                ozet.EtkinlikGunuBasligi = gun.Value == bugun
                    ? "Bugünkü etkinlikler"
                    : $"Sıradaki etkinlik günü · {gun.Value.ToString("d MMMM dddd", Tr)}";

                ozet.GununEtkinlikleri = etkinlikler
                    .Where(e => e.Tarih.Date == gun.Value)
                    .Select(e => new GunlukEtkinlik
                    {
                        Saat = e.Tarih.ToString("HH:mm"),
                        Etkinlik = e.Ad,
                        Tur = e.TurMetni,
                        Merkez = e.Merkez?.Ad ?? "",
                        Doluluk = e.DolulukMetni
                    })
                    .ToList();
            }
            else
            {
                ozet.EtkinlikGunuBasligi = "Bugünkü etkinlikler";
            }

            // ---------------- Merkezlere göre bilet satışı (bu ay) ----------------
            // Bu ay hiç satışı olmayan merkezler de 0 ile listede görünsün
            var merkezAdlari = context.Merkezler.AsNoTracking().Select(m => m.Ad).ToList();
            var satislar = buAy.GroupBy(b => b.Etkinlik.Merkez?.Ad ?? "-")
                               .ToDictionary(g => g.Key, g => g.Count());

            ozet.MerkezSatislari = merkezAdlari
                .Select(ad => new KategoriDegeri { Ad = ad, Deger = satislar.GetValueOrDefault(ad) })
                .OrderBy(k => k.Deger)              // yatay çubukta en çok satan en üstte görünsün
                .ToList();

            return ozet;
        }

        /// <summary>Listede kısa görünsün: "Renk Söyleşileri (16.12)"</summary>
        private static string KisaAd(Etkinlik e) => $"{e.Ad} ({e.Tarih:dd.MM})";
    }
}
