using System.Linq.Expressions;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.DataAccess.Repositories
{
    /// <summary>
    /// GENERIC REPOSITORY ARAYÜZÜ (INTERFACE)
    ///
    /// "Repository" (depo) tasarım deseni: veritabanı işlemlerini tek bir yerde toplar.
    /// Üst katmanlar (Business, UI) SQL'i ya da EF Core ayrıntılarını bilmez;
    /// sadece "ekle, getir, sil" der.
    ///
    /// NEDEN GENERIC (&lt;T&gt;)?
    /// Merkez, Eser, Sergi, Etkinlik... hepsi için ekle/güncelle/sil kodu aynıdır.
    /// 8 tablo için 8 kez aynı kodu yazmak yerine BİR KEZ yazıp T yerine istediğimiz
    /// sınıfı koyarız:   IRepository&lt;Merkez&gt;, IRepository&lt;Eser&gt; ...
    ///
    /// KISIT: "where T : BaseEntity" -> T mutlaka bir varlık sınıfı olmalı.
    /// Böylece IRepository&lt;string&gt; gibi anlamsız bir kullanım derleme hatası verir,
    /// ve her T'nin Id özelliği olduğunu bildiğimiz için Id ile arama yapabiliriz.
    ///
    /// NEDEN INTERFACE?
    /// Üst katmanlar somut sınıfa değil bu arayüze bağımlı olur. İleride EF Core
    /// yerine başka bir yöntem kullansak, sadece bu arayüzü uygulayan yeni bir
    /// sınıf yazarız; servisler değişmez. (SOLID'deki "D": Bağımlılığın Tersine Çevrilmesi)
    /// </summary>
    public interface IRepository<T> where T : BaseEntity
    {
        /// <summary>Tablodaki tüm kayıtları getirir.</summary>
        /// <param name="dahilEdilecekler">
        /// İlişkili tablolar da gelsin mi? Örn: TumunuGetir(e => e.Sanatci)
        /// eserlerle birlikte sanatçılarını da getirir (SQL'deki JOIN).
        /// </param>
        List<T> TumunuGetir(params Expression<Func<T, object>>[] dahilEdilecekler);

        /// <summary>Koşula uyan kayıtları getirir. Örn: Filtrele(s => s.MerkezId == 3)</summary>
        List<T> Filtrele(Expression<Func<T, bool>> kosul,
                         params Expression<Func<T, object>>[] dahilEdilecekler);

        /// <summary>Id'ye göre tek kayıt getirir; bulamazsa null döner.</summary>
        T? IdIleGetir(int id);

        void Ekle(T varlik);

        void Guncelle(T varlik);

        void Sil(int id);

        /// <summary>Koşula uyan en az bir kayıt var mı? Örn: VarMi(m => m.Ad == "Urla")</summary>
        bool VarMi(Expression<Func<T, bool>> kosul);

        int Say();
    }
}
