using System.Data;
using Microsoft.EntityFrameworkCore;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>
    /// BİLET SERVİSİ - Gişe ekranının arkasındaki iş kuralları.
    ///
    /// NEDEN BaseServis'TEN TÜREMEDİ?
    /// Bilet, diğer kayıtlar gibi "formu doldur, kaydet" mantığıyla eklenmez.
    /// Satışın kendine özgü adımları var: kontenjan kontrolü, bilet türünün
    /// ziyaretçiye uygunluğu, fiyatın hesaplanması, birden fazla biletin aynı anda
    /// kesilmesi. Bilet için BaseServis'teki genel Ekle() metodunun kullanılması
    /// bu kuralları atlatmak olurdu. Bu yüzden ayrı ve kendine özgü bir servis.
    /// </summary>
    public class BiletServisi
    {
        public const int TekSeferdeEnFazla = 10;

        /// <summary>
        /// Gişe ekranında, satıştan önce toplam tutarı göstermek için.
        /// ÇOK BİÇİMLİLİK: BiletFabrikasi seçilen türe göre doğru nesneyi üretir,
        /// FiyatHesapla() o türün kuralıyla çalışır (Tam: 400, Öğrenci: 200, Müzekart: 0).
        /// </summary>
        public decimal ToplamTutar(int etkinlikId, BiletTuru tur, int adet)
        {
            using var context = new SanatMerkeziContext();
            Etkinlik etkinlik = context.Etkinlikler.AsNoTracking().FirstOrDefault(e => e.Id == etkinlikId)
                                ?? throw new KayitBulunamadiException("Etkinlik", etkinlikId);

            Bilet ornek = BiletFabrikasi.Olustur(tur);
            return ornek.FiyatHesapla(etkinlik.Ucret) * adet;
        }

        /// <summary>
        /// BİLET SATIŞI. Kurallar:
        ///  1. Oturum açık olmalı (satışı kimin yaptığı kaydedilir)
        ///  2. Adet 1-10 arası
        ///  3. Etkinlik başlamamış olmalı
        ///  4. Öğrenci bileti sadece öğrenciye, müzekart bileti sadece müzekartlıya
        ///  5. Kontenjan yetmeli -> yetmezse KontenjanDoluException
        ///
        /// İŞLEM (TRANSACTION): Kontenjan sayımı ve biletlerin kaydı tek bir işlem içinde.
        /// Serializable seviyesi, iki gişe aynı anda son yeri satmaya çalışırsa
        /// ikisinin birden başarılı olmasını engeller. Bir hata olursa hiçbir bilet kaydedilmez.
        /// </summary>
        public List<Bilet> BiletSat(int etkinlikId, int ziyaretciId, BiletTuru tur, int adet)
        {
            if (!Oturum.AcikMi)
                throw new SanatMerkeziException("Bilet satmak için giriş yapmalısınız.");

            var hatalar = new List<string>();
            if (adet < 1 || adet > TekSeferdeEnFazla)
                hatalar.Add($"Tek seferde 1 ile {TekSeferdeEnFazla} arasında bilet satılabilir.");

            using var context = new SanatMerkeziContext();
            using var islem = context.Database.BeginTransaction(IsolationLevel.Serializable);

            Etkinlik etkinlik = context.Etkinlikler.FirstOrDefault(e => e.Id == etkinlikId)
                                ?? throw new KayitBulunamadiException("Etkinlik", etkinlikId);
            Ziyaretci ziyaretci = context.Ziyaretciler.FirstOrDefault(z => z.Id == ziyaretciId)
                                  ?? throw new KayitBulunamadiException("Ziyaretçi", ziyaretciId);

            if (etkinlik.Tarih < DateTime.Now)
                hatalar.Add("Başlamış ya da geçmiş bir etkinliğe bilet satılamaz.");

            if (tur == BiletTuru.Ogrenci && !ziyaretci.OgrenciMi)
                hatalar.Add($"{ziyaretci.AdSoyad} öğrenci olarak kayıtlı değil; öğrenci bileti satılamaz.");

            if (tur == BiletTuru.MuzeKart && !ziyaretci.MuzeKartVarMi)
                hatalar.Add($"{ziyaretci.AdSoyad} için kayıtlı müzekart yok; müzekart bileti satılamaz.");

            if (hatalar.Count > 0)
                throw new DogrulamaException(hatalar);

            int satilan = context.Biletler.Count(b => b.EtkinlikId == etkinlikId);
            int kalan = etkinlik.Kontenjan - satilan;
            if (adet > kalan)
                throw new KontenjanDoluException(etkinlik.Ad, etkinlik.Kontenjan, kalan, adet);

            var biletler = new List<Bilet>();
            for (int i = 0; i < adet; i++)
            {
                Bilet bilet = BiletFabrikasi.Olustur(tur);          // TamBilet / OgrenciBilet / MuzeKartBilet
                bilet.EtkinlikId = etkinlikId;
                bilet.ZiyaretciId = ziyaretciId;
                bilet.Fiyat = bilet.FiyatHesapla(etkinlik.Ucret);  // çok biçimli çağrı
                bilet.SatanPersonel = Oturum.KullaniciAdi;
                bilet.SatisTarihi = DateTime.Now;
                biletler.Add(bilet);
            }

            context.Biletler.AddRange(biletler);
            context.SaveChanges();
            islem.Commit();     // Buraya kadar hata olmadıysa kalıcı hale getir

            return biletler;
        }

        /// <summary>Bilet iptali: sadece henüz başlamamış etkinliklerin biletleri iptal edilebilir.</summary>
        public void BiletIptal(int biletId)
        {
            using var context = new SanatMerkeziContext();
            Bilet bilet = context.Biletler.Include(b => b.Etkinlik).FirstOrDefault(b => b.Id == biletId)
                          ?? throw new KayitBulunamadiException("Bilet", biletId);

            if (bilet.Etkinlik.Tarih < DateTime.Now)
                throw new DogrulamaException("Başlamış ya da geçmiş bir etkinliğin bileti iptal edilemez.");

            context.Biletler.Remove(bilet);
            context.SaveChanges();
        }

        /// <summary>Bir etkinliğe satılan biletler (ziyaretçi bilgisiyle).</summary>
        public List<Bilet> EtkinlikBiletleri(int etkinlikId)
        {
            using var context = new SanatMerkeziContext();
            return context.Biletler.AsNoTracking()
                          .Include(b => b.Ziyaretci)
                          .Where(b => b.EtkinlikId == etkinlikId)
                          .OrderByDescending(b => b.SatisTarihi)
                          .ToList();
        }

        /// <summary>Bir ziyaretçinin aldığı biletler, etkinlik bilgisiyle (AI Asistan geçmişi için).</summary>
        public List<Bilet> ZiyaretciBiletleri(int ziyaretciId)
        {
            using var context = new SanatMerkeziContext();
            return context.Biletler.AsNoTracking()
                          .Include(b => b.Etkinlik).ThenInclude(e => e.Merkez)
                          .Where(b => b.ZiyaretciId == ziyaretciId)
                          .OrderByDescending(b => b.Etkinlik.Tarih)
                          .ToList();
        }

        /// <summary>Son satışlar (gişe ekranındaki geçmiş listesi ve raporlar için).</summary>
        public List<Bilet> SonSatislar(int adet = 50)
        {
            using var context = new SanatMerkeziContext();
            return context.Biletler.AsNoTracking()
                          .Include(b => b.Ziyaretci)
                          .Include(b => b.Etkinlik).ThenInclude(e => e.Merkez)
                          .OrderByDescending(b => b.SatisTarihi)
                          .Take(adet)
                          .ToList();
        }
    }
}