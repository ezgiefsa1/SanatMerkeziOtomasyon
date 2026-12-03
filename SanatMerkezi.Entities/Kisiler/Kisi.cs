using System.ComponentModel.DataAnnotations.Schema;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities.Kisiler
{
    /// <summary>
    /// KİŞİ - SOYUT SINIF (KALITIM HİYERARŞİSİNİN ORTASI)
    ///
    ///     BaseEntity
    ///        └── Kisi (abstract)
    ///              ├── Sanatci
    ///              ├── Ziyaretci
    ///              └── Personel
    ///
    /// Sanatçı, ziyaretçi ve personelin hepsinin adı-soyadı vardır.
    /// Bu ortak alanları bir kez burada tanımlarız.
    ///
    /// KAPSÜLLEME (ENCAPSULATION):
    /// Ad ve Soyad alanları "private" değişkenlerde (_ad, _soyad) tutulur.
    /// Dışarıdan doğrudan değişkene erişilemez; sadece property üzerinden erişilir.
    /// Property'nin set bloğunda gelen değeri temizliyoruz (Trim) ve boş olmasını
    /// engelliyoruz. Böylece nesne hiçbir zaman "adı boş" geçersiz bir duruma düşmez.
    /// </summary>
    public abstract class Kisi : BaseEntity
    {
        private string _ad = string.Empty;
        private string _soyad = string.Empty;

        public string Ad
        {
            get => _ad;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ad boş bırakılamaz.");
                _ad = value.Trim();
            }
        }

        public string Soyad
        {
            get => _soyad;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Soyad boş bırakılamaz.");
                _soyad = value.Trim();
            }
        }

        /// <summary>
        /// Hesaplanan (computed) property. Veritabanında sütunu YOKTUR,
        /// [NotMapped] ile EF Core'a "bunu tabloya ekleme" diyoruz.
        /// Grid'lerde tek sütunda ad-soyad göstermek için kullanılır.
        /// </summary>
        [NotMapped]
        public string AdSoyad => $"{Ad} {Soyad}";

        /// <summary>
        /// ÇOK BİÇİMLİLİK (POLYMORPHISM) - SOYUT METOT
        ///
        /// Her kişi türü kendini farklı özetler:
        ///  - Sanatçı:   "Halil Yörük (1858) - Türk"
        ///  - Ziyaretçi: "Deniz Aydın - Öğrenci - Bülten aboneliği var"
        ///  - Personel:  "Ece Kara (ece.admin) - Yönetici"
        ///
        /// "abstract" olduğu için gövdesi yok; alt sınıflar "override" etmek ZORUNDA.
        /// Bir List&lt;Kisi&gt; üzerinde dönüp kisi.BilgiOzeti() dediğimizde,
        /// nesnenin gerçek türüne göre doğru metot çalışır. Bu çok biçimliliktir.
        /// </summary>
        public abstract string BilgiOzeti();

        public override string ToString() => AdSoyad;
    }
}
