using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.DataAccess.Repositories;
using SanatMerkezi.Entities;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>ESER SERVİSİ</summary>
    public class EserServisi : BaseServis<Eser>
    {
        protected override string KayitTuruAdi => "Eser";

        /// <summary>Eser listesinde sanatçı adını da gösterebilmek için sanatçıyı birlikte getir.</summary>
        protected override Expression<Func<Eser, object>>[] ListeIliskileri => new Expression<Func<Eser, object>>[] { e => e.Sanatci };

        protected override void Dogrula(Eser eser, List<string> hatalar)
        {
            ZorunluMetin(eser.Ad, "Eser adı", 150, hatalar);
            UzunlukKontrol(eser.Teknik, "Teknik", 100, hatalar);
            UzunlukKontrol(eser.Boyut, "Boyut", 50, hatalar);
            UzunlukKontrol(eser.EnvanterNo, "Envanter no", 30, hatalar);
            UzunlukKontrol(eser.Aciklama, "Açıklama", 4000, hatalar);

            if (eser.Yil.HasValue && eser.Yil > DateTime.Today.Year)
                hatalar.Add("Eser yılı gelecekte olamaz.");

            if (!Enum.IsDefined(eser.Durum))
                hatalar.Add("Eser durumu geçerli değil.");

            // Çok büyük resimler veritabanını ve ekranları yavaşlatır.
            const int enFazlaGorselBayt = 5 * 1024 * 1024;   // 5 MB
            if (eser.Gorsel != null && eser.Gorsel.Length > enFazlaGorselBayt)
                hatalar.Add("Eser görseli en fazla 5 MB olabilir. Daha küçük bir resim seçin.");

            if (eser.SanatciId <= 0)
            {
                hatalar.Add("Sanatçı seçilmelidir.");
                return;
            }

            // Eser, sanatçısı doğmadan önce yapılmış olamaz.
            var sanatci = ContextIleCalistir(c => c.Sanatcilar.AsNoTracking().FirstOrDefault(s => s.Id == eser.SanatciId));
            if (sanatci == null)
                hatalar.Add("Seçilen sanatçı bulunamadı.");
            else if (eser.Yil.HasValue && sanatci.DogumYili.HasValue && eser.Yil < sanatci.DogumYili)
                hatalar.Add($"Eser yılı ({eser.Yil}), sanatçının doğum yılından ({sanatci.DogumYili}) önce olamaz.");
        }

        /// <summary>
        /// Koleksiyon ekranı için: eserler sanatçısı, sergileri ve sergilerin merkezleriyle birlikte.
        /// Include + ThenInclude: ilişkinin ilişkisini (Eser -> Sergi -> Merkez) tek sorguda getirir.
        /// Merkez filtresi ve detay panelindeki "Sergide" bilgisi bunu kullanıyor.
        /// </summary>
        public List<Eser> KoleksiyonListesi()
            => ContextIleCalistir(c => c.Eserler.AsNoTracking()
                .Include(e => e.Sanatci)
                .Include(e => e.Sergiler).ThenInclude(s => s.Merkez)
                .OrderBy(e => e.Ad)
                .ToList());

        /// <summary>
        /// Sadece açıklama (sergi metni) alanını kaydeder. Detay panelindeki "Açıklamaya Kaydet" düğmesi için.
        /// Eserin tamamını güncellemek yerine veritabanından taze kaydı alıp tek alanı değiştiriyoruz;
        /// böylece görsel, sergiler gibi diğer alanlara dokunulmaz.
        /// </summary>
        public void AciklamaKaydet(int eserId, string? metin)
        {
            var hatalar = new List<string>();
            UzunlukKontrol(metin, "Açıklama", 4000, hatalar);
            if (hatalar.Count > 0)
                throw new DogrulamaException(hatalar);

            ContextIleCalistir(c =>
            {
                Eser eser = c.Eserler.Find(eserId) ?? throw new KayitBulunamadiException(KayitTuruAdi, eserId);
                eser.Aciklama = metin?.Trim();
                return c.SaveChanges();
            });
        }
    }

    /// <summary>
    /// SERGİ SERVİSİ
    /// Ayrıca Sergi-Eser çoka-çok ilişkisini yöneten özel metotlar içerir.
    /// </summary>
    public class SergiServisi : BaseServis<Sergi>
    {
        protected override string KayitTuruAdi => "Sergi";

        protected override Expression<Func<Sergi, object>>[] ListeIliskileri => new Expression<Func<Sergi, object>>[] { s => s.Merkez };

        protected override string SilmeEngeliMesaji =>
            "Bu sergiye bağlı etkinlikler var. Önce etkinlikleri silin ya da sergi bağlantılarını kaldırın.";

        protected override void Dogrula(Sergi sergi, List<string> hatalar)
        {
            ZorunluMetin(sergi.Ad, "Sergi adı", 150, hatalar);
            UzunlukKontrol(sergi.Aciklama, "Açıklama", 4000, hatalar);

            if (sergi.MerkezId <= 0)
                hatalar.Add("Serginin açılacağı merkez seçilmelidir.");

            // Kalıcı sergide (BitisTarihi boş) bu kural atlanır.
            if (sergi.BitisTarihi.HasValue && sergi.BitisTarihi.Value.Date < sergi.BaslangicTarihi.Date)
                hatalar.Add("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        /// <summary>Sergide bulunan eserlerin Id'lerini getirir (düzenleme ekranında işaretli göstermek için).</summary>
        public List<int> EserIdleriniGetir(int sergiId)
        {
            return ContextIleCalistir(c => c.Sergiler
                .Where(s => s.Id == sergiId)
                .SelectMany(s => s.Eserler.Select(e => e.Id))
                .ToList());
        }

        /// <summary>
        /// Sergideki eserleri verilen listeyle değiştirir (çoka-çok ilişkinin güncellenmesi).
        /// EF Core, ara tablo SergiEserleri'ne gerekli INSERT/DELETE komutlarını kendisi üretir.
        /// </summary>
        public void EserleriAyarla(int sergiId, IEnumerable<int> eserIdleri)
        {
            var idler = eserIdleri.Distinct().ToList();

            using var context = new SanatMerkeziContext();

            Sergi sergi = context.Sergiler
                                 .Include(s => s.Eserler)
                                 .FirstOrDefault(s => s.Id == sergiId)
                          ?? throw new KayitBulunamadiException(KayitTuruAdi, sergiId);

            List<Eser> secilenEserler = context.Eserler.Where(e => idler.Contains(e.Id)).ToList();

            sergi.Eserler.Clear();
            sergi.Eserler.AddRange(secilenEserler);

            context.SaveChanges();
        }
    }

    /// <summary>
    /// ETKİNLİK SERVİSİ
    /// Generic Repository yerine etkinliğe özel EtkinlikRepository'yi kullanır
    /// (RepositoryOlustur metodunu ezerek).
    /// </summary>
    public class EtkinlikServisi : BaseServis<Etkinlik>
    {
        protected override string KayitTuruAdi => "Etkinlik";

        /// <summary>Listede merkez ve sergi adları ile satılan bilet sayısı da görünsün diye.</summary>
        protected override Expression<Func<Etkinlik, object>>[] ListeIliskileri =>
            new Expression<Func<Etkinlik, object>>[] { e => e.Merkez, e => e.Sergi, e => e.Biletler };

        protected override string SilmeEngeliMesaji =>
            "Bu etkinlik için satılmış biletler var. Bilet kayıtları korunmak için etkinlik silinemez.";

        protected override IRepository<Etkinlik> RepositoryOlustur(SanatMerkeziContext context)
            => new EtkinlikRepository(context);

        protected override void Dogrula(Etkinlik etkinlik, List<string> hatalar)
        {
            ZorunluMetin(etkinlik.Ad, "Etkinlik adı", 150, hatalar);
            UzunlukKontrol(etkinlik.Aciklama, "Açıklama", 4000, hatalar);

            if (etkinlik.MerkezId <= 0)
                hatalar.Add("Etkinliğin yapılacağı merkez seçilmelidir.");

            if (etkinlik.SureDakika <= 0 || etkinlik.SureDakika > 600)
                hatalar.Add("Süre 1 ile 600 dakika arasında olmalıdır.");

            if (etkinlik.Kontenjan <= 0)
                hatalar.Add("Kontenjan en az 1 olmalıdır.");

            // Yeni etkinlik geçmiş bir tarihe eklenemez.
            if (etkinlik.Id == 0 && etkinlik.Tarih < DateTime.Now)
                hatalar.Add("Yeni etkinliğin tarihi geçmişte olamaz.");

            // Bağlı sergi seçildiyse: sergi aynı merkezde olmalı ve etkinlik tarihinde açık olmalı.
            if (etkinlik.SergiId.HasValue)
            {
                var sergi = ContextIleCalistir(c => c.Sergiler.AsNoTracking().FirstOrDefault(s => s.Id == etkinlik.SergiId));
                if (sergi == null)
                    hatalar.Add("Seçilen sergi bulunamadı.");
                else
                {
                    if (sergi.MerkezId != etkinlik.MerkezId)
                        hatalar.Add("Seçilen sergi, etkinliğin merkezinde değil.");
                    if (etkinlik.Tarih.Date < sergi.BaslangicTarihi.Date ||
                        (sergi.BitisTarihi.HasValue && etkinlik.Tarih.Date > sergi.BitisTarihi.Value.Date))
                        hatalar.Add($"Etkinlik tarihi, serginin açık olduğu tarihler ({sergi.TarihAraligi}) dışında.");
                }
            }

            // Güncellemede kontenjan, şimdiye kadar satılmış bilet sayısının altına düşürülemez.
            if (etkinlik.Id > 0)
            {
                int satilan = SatilanBiletSayisi(etkinlik.Id);
                if (etkinlik.Kontenjan < satilan)
                    hatalar.Add($"Bu etkinliğe {satilan} bilet satılmış; kontenjan {satilan}'den az olamaz.");
            }
        }

        public List<Etkinlik> YaklasanEtkinlikler()
            => ContextIleCalistir(c => new EtkinlikRepository(c).YaklasanEtkinlikler());

        public int SatilanBiletSayisi(int etkinlikId)
            => ContextIleCalistir(c => new EtkinlikRepository(c).SatilanBiletSayisi(etkinlikId));

        public int KalanKontenjan(int etkinlikId)
            => ContextIleCalistir(c => new EtkinlikRepository(c).KalanKontenjan(etkinlikId));

        // ---------------- GİŞE TAKVİMİ ----------------

        /// <summary>Verilen günün haftasının pazartesisi (Türkiye'de hafta pazartesi başlar).</summary>
        public static DateTime HaftaninPazartesisi(DateTime gun)
            => gun.Date.AddDays(-(((int)gun.DayOfWeek + 6) % 7));

        /// <summary>Bir haftanın (pazartesiden itibaren 7 gün) etkinlikleri, doluluk için biletleriyle.</summary>
        public List<Etkinlik> HaftaProgrami(DateTime haftaBasi)
        {
            DateTime bas = HaftaninPazartesisi(haftaBasi);
            DateTime son = bas.AddDays(7);
            return ContextIleCalistir(c => c.Etkinlikler.AsNoTracking()
                .Include(e => e.Merkez)
                .Include(e => e.Biletler)
                .Where(e => e.Tarih >= bas && e.Tarih < son)
                .OrderBy(e => e.Tarih)
                .ToList());
        }

        /// <summary>
        /// Gişe açıldığında gösterilecek hafta: sıradaki etkinliğin haftası.
        /// (Bu hafta etkinlik kalmadıysa görevli boş bir takvimle karşılaşmasın.)
        /// </summary>
        public DateTime SiradakiEtkinlikHaftasi()
        {
            DateTime? ilk = ContextIleCalistir(c => c.Etkinlikler
                .Where(e => e.Tarih >= DateTime.Now)
                .OrderBy(e => e.Tarih)
                .Select(e => (DateTime?)e.Tarih)
                .FirstOrDefault());
            return HaftaninPazartesisi(ilk ?? DateTime.Today);
        }
    }
}
