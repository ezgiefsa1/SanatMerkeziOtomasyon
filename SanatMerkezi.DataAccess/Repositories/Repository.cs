using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.DataAccess.Repositories
{
    /// <summary>
    /// GENERIC REPOSITORY - IRepository&lt;T&gt; ARAYÜZÜNÜN EF CORE İLE GERÇEKLEŞTİRİLMESİ
    ///
    /// Kullanım örneği:
    ///     using var context = new SanatMerkeziContext();
    ///     IRepository&lt;Merkez&gt; repo = new Repository&lt;Merkez&gt;(context);
    ///     repo.Ekle(new Merkez { Ad = "Sanat Merkezi Urla" });
    ///     List&lt;Merkez&gt; hepsi = repo.TumunuGetir();
    ///
    /// "protected" alanlar: Bu sınıftan türeyen sınıflar (ör. EtkinlikRepository)
    /// _context ve Tablo alanlarına erişebilir, dışarıdakiler erişemez. (Kapsülleme)
    ///
    /// "virtual" metotlar: Türeyen sınıflar gerekirse bu metotları ezebilir (override).
    /// </summary>
    public class Repository<T> : IRepository<T> where T : BaseEntity
    {
        protected readonly SanatMerkeziContext _context;

        /// <summary>Bu repository'nin çalıştığı tablo. Örn: T = Merkez ise Merkezler tablosu.</summary>
        protected DbSet<T> Tablo => _context.Set<T>();

        public Repository(SanatMerkeziContext context)
        {
            _context = context;
        }

        public virtual List<T> TumunuGetir(params Expression<Func<T, object>>[] dahilEdilecekler)
        {
            return SorguHazirla(dahilEdilecekler).ToList();
        }

        public virtual List<T> Filtrele(Expression<Func<T, bool>> kosul,
                                        params Expression<Func<T, object>>[] dahilEdilecekler)
        {
            return SorguHazirla(dahilEdilecekler).Where(kosul).ToList();
        }

        public virtual T? IdIleGetir(int id)
        {
            // Find önce bellekte (takip edilen nesnelerde) arar, yoksa veritabanına gider.
            return Tablo.Find(id);
        }

        public virtual void Ekle(T varlik)
        {
            Tablo.Add(varlik);
            _context.SaveChanges();     // INSERT komutu burada çalışır
        }

        public virtual void Guncelle(T varlik)
        {
            Tablo.Update(varlik);
            _context.SaveChanges();     // UPDATE
        }

        public virtual void Sil(int id)
        {
            T? varlik = Tablo.Find(id);
            if (varlik == null)
                return;

            Tablo.Remove(varlik);
            _context.SaveChanges();     // DELETE
        }

        public bool VarMi(Expression<Func<T, bool>> kosul)
        {
            return Tablo.Any(kosul);
        }

        public int Say()
        {
            return Tablo.Count();
        }

        /// <summary>
        /// Ortak yardımcı: istenen ilişkili tabloları sorguya ekler (Include = JOIN).
        /// AsNoTracking: Sadece okuyacağımız listeler için EF Core'un değişiklik takibini
        /// kapatır; liste ekranları daha hızlı yüklenir.
        /// </summary>
        protected IQueryable<T> SorguHazirla(Expression<Func<T, object>>[] dahilEdilecekler)
        {
            IQueryable<T> sorgu = Tablo.AsNoTracking();

            foreach (var dahil in dahilEdilecekler)
            {
                sorgu = sorgu.Include(dahil);
            }

            return sorgu;
        }
    }
}
