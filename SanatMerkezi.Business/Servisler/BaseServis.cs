using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.DataAccess.Repositories;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>
    /// TÜM SERVİSLERİN ATASI - SOYUT GENERIC SINIF
    ///
    /// Servis = iş kurallarının uygulandığı yer. Arayüz (UI) veritabanına doğrudan
    /// gitmez; "merkezServisi.Ekle(merkez)" der. Servis önce kuralları kontrol eder,
    /// kurallar uygunsa repository aracılığıyla kaydeder.
    ///
    ///     UI  ──►  Servis (kurallar)  ──►  Repository (veritabanı)
    ///
    /// ŞABLON METOT (TEMPLATE METHOD) TASARIM DESENİ:
    /// Ekle() metodunun ADIMLARI her tablo için aynıdır:
    ///     1) doğrula  2) hata varsa fırlat  3) kaydet
    /// Ama 1. adımın İÇERİĞİ (hangi kurallar?) her tabloda farklıdır.
    /// Bu yüzden adımları burada sabitliyoruz, kuralları ise alt sınıflara
    /// "abstract Dogrula()" metodu ile bırakıyoruz. Her servis kendi kurallarını yazar.
    ///   - MerkezServisi.Dogrula   -> "ad boş olamaz, aynı adda merkez olamaz"
    ///   - SergiServisi.Dogrula    -> "bitiş tarihi başlangıçtan önce olamaz"
    ///   - EtkinlikServisi.Dogrula -> "kontenjan satılan biletten az olamaz"
    /// Bu, çok biçimliliğin projedeki en güçlü örneklerinden biridir.
    /// </summary>
    public abstract class BaseServis<T> where T : BaseEntity
    {
        /// <summary>Hata mesajlarında kullanılacak kayıt adı, ör. "Merkez", "Sergi".</summary>
        protected abstract string KayitTuruAdi { get; }

        /// <summary>
        /// Listelerken birlikte getirilecek ilişkili tablolar.
        /// Varsayılan: hiçbiri. Örneğin EserServisi bunu ezip sanatçıyı da getirir.
        /// </summary>
        protected virtual Expression<Func<T, object>>[] ListeIliskileri => Array.Empty<Expression<Func<T, object>>>();

        /// <summary>Bağlı kayıt yüzünden silme başarısız olursa gösterilecek mesaj. Alt sınıflar özelleştirir.</summary>
        protected virtual string SilmeEngeliMesaji =>
            $"Bu {KayitTuruAdi.ToLower()} kaydına bağlı başka kayıtlar olduğu için silinemez.";

        /// <summary>
        /// İŞ KURALLARI. Her alt sınıf bu metodu YAZMAK ZORUNDADIR (abstract).
        /// Kurala uymayan her durum için listeye bir mesaj eklenir.
        /// </summary>
        protected abstract void Dogrula(T varlik, List<string> hatalar);

        /// <summary>
        /// Hangi repository kullanılacak? Varsayılan: generic Repository&lt;T&gt;.
        /// EtkinlikServisi bunu ezip özel EtkinlikRepository'yi kullanır.
        /// </summary>
        protected virtual IRepository<T> RepositoryOlustur(SanatMerkeziContext context)
            => new Repository<T>(context);

        // ============================ CRUD İŞLEMLERİ ============================

        public virtual List<T> Listele()
            => Calistir(repo => repo.TumunuGetir(ListeIliskileri));

        public T Getir(int id)
            => Calistir(repo => repo.IdIleGetir(id))
               ?? throw new KayitBulunamadiException(KayitTuruAdi, id);

        public virtual void Ekle(T varlik)
        {
            DogrulaVeyaFirlat(varlik);
            Calistir(repo => repo.Ekle(varlik));
        }

        public virtual void Guncelle(T varlik)
        {
            if (varlik.Id <= 0)
                throw new SanatMerkeziException("Güncellenecek kayıt seçilmedi.");

            DogrulaVeyaFirlat(varlik);
            Calistir(repo => repo.Guncelle(varlik));
        }

        public virtual void Sil(int id)
        {
            try
            {
                Calistir(repo =>
                {
                    if (repo.IdIleGetir(id) == null)
                        throw new KayitBulunamadiException(KayitTuruAdi, id);
                    repo.Sil(id);
                });
            }
            catch (DbUpdateException ex)
            {
                // Veritabanındaki "Restrict" kuralı silmeyi engelledi.
                // Teknik SQL hatasını kullanıcının anlayacağı bir mesaja çeviriyoruz.
                throw new IliskiliKayitException(SilmeEngeliMesaji, ex);
            }
        }

        /// <summary>
        /// Doğrulama kurallarını çalıştırır; en az bir hata varsa hepsini
        /// tek bir DogrulamaException içinde fırlatır.
        /// public: Arayüz, kaydetmeden önce sadece kontrol etmek isterse de kullanabilir.
        /// </summary>
        public void DogrulaVeyaFirlat(T varlik)
        {
            if (varlik == null)
                throw new ArgumentNullException(nameof(varlik));

            var hatalar = new List<string>();
            Dogrula(varlik, hatalar);       // <- hangi sınıfın Dogrula'sı çalışacağı nesneye göre belirlenir

            if (hatalar.Count > 0)
                throw new DogrulamaException(hatalar);
        }

        // ============================ YARDIMCILAR ============================

        /// <summary>
        /// Her işlem için yeni bir veritabanı bağlamı açar, işi yapar ve kapatır.
        /// "using" sayesinde bağlantı, hata olsa bile mutlaka kapatılır.
        /// Masaüstü uygulamalarda tek bir bağlamı uzun süre açık tutmak,
        /// eski verilerin görünmesine yol açabileceği için bu yöntemi seçtik.
        /// </summary>
        protected TSonuc Calistir<TSonuc>(Func<IRepository<T>, TSonuc> islem)
        {
            using var context = new SanatMerkeziContext();
            return islem(RepositoryOlustur(context));
        }

        protected void Calistir(Action<IRepository<T>> islem)
        {
            using var context = new SanatMerkeziContext();
            islem(RepositoryOlustur(context));
        }

        /// <summary>Repository'nin yetmediği özel sorgular için doğrudan bağlam ile çalışır.</summary>
        protected TSonuc ContextIleCalistir<TSonuc>(Func<SanatMerkeziContext, TSonuc> islem)
        {
            using var context = new SanatMerkeziContext();
            return islem(context);
        }

        /// <summary>Zorunlu metin alanı kontrolü: boş mu, çok mu uzun?</summary>
        protected static void ZorunluMetin(string? deger, string alanAdi, int enFazla, List<string> hatalar)
        {
            if (string.IsNullOrWhiteSpace(deger))
                hatalar.Add($"{alanAdi} boş bırakılamaz.");
            else if (deger.Length > enFazla)
                hatalar.Add($"{alanAdi} en fazla {enFazla} karakter olabilir.");
        }

        /// <summary>İsteğe bağlı metin alanı: boş olabilir ama çok uzun olamaz.</summary>
        protected static void UzunlukKontrol(string? deger, string alanAdi, int enFazla, List<string> hatalar)
        {
            if (!string.IsNullOrEmpty(deger) && deger.Length > enFazla)
                hatalar.Add($"{alanAdi} en fazla {enFazla} karakter olabilir.");
        }
    }
}
