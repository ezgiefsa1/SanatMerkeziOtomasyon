using Microsoft.EntityFrameworkCore;
using SanatMerkezi.DataAccess.OrnekVeri;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.DataAccess.Context
{
    /// <summary>
    /// VERİTABANI BAĞLAMI (DbContext) - EF CORE'UN KALBİ
    ///
    /// Bu sınıf C# dünyası ile SQL Server arasındaki köprüdür.
    ///  - Her DbSet bir tabloyu temsil eder.  (Merkezler -> "Merkezler" tablosu)
    ///  - context.Merkezler.Add(...) ile kayıt eklenir,
    ///  - context.SaveChanges() ile değişiklikler veritabanına yazılır.
    ///
    /// KALITIM: EF Core'un hazır "DbContext" sınıfından türetiyoruz ve
    /// OnConfiguring / OnModelCreating metotlarını EZİYORUZ (override).
    /// Yani kendi projemizde de çok biçimliliği hazır bir kütüphane üzerinde kullanıyoruz.
    /// </summary>
    public class SanatMerkeziContext : DbContext
    {
        /// <summary>Parametresiz yapıcı: bağlantı cümlesi VeritabaniAyarlari'ndan alınır.</summary>
        public SanatMerkeziContext()
        {
        }

        /// <summary>Dışarıdan ayar verilerek oluşturmak için (ör. test amaçlı).</summary>
        public SanatMerkeziContext(DbContextOptions<SanatMerkeziContext> options) : base(options)
        {
        }

        // ---------------- TABLOLAR ----------------
        // "=> Set<T>()" yazımı, DbSet'leri kısa ve null uyarısı vermeyecek şekilde tanımlar.
        public DbSet<Merkez> Merkezler => Set<Merkez>();
        public DbSet<Sanatci> Sanatcilar => Set<Sanatci>();
        public DbSet<Eser> Eserler => Set<Eser>();
        public DbSet<Sergi> Sergiler => Set<Sergi>();
        public DbSet<Etkinlik> Etkinlikler => Set<Etkinlik>();
        public DbSet<Ziyaretci> Ziyaretciler => Set<Ziyaretci>();
        public DbSet<Personel> Personeller => Set<Personel>();

        /// <summary>
        /// Tek DbSet ama 3 sınıf (TamBilet, OgrenciBilet, MuzeKartBilet) aynı tabloda tutulur.
        /// context.Biletler'den okunan her kayıt, BiletTipi sütununa göre doğru alt sınıf olarak gelir.
        /// </summary>
        public DbSet<Bilet> Biletler => Set<Bilet>();

        /// <summary>
        /// Hangi veritabanına bağlanılacağını belirler.
        /// IsConfigured kontrolü: dışarıdan ayar verilmişse (2. yapıcı) onu bozmamak için.
        ///
        /// UseSeeding / UseAsyncSeeding (EF Core 9 ile gelen özellik):
        /// "Update-Database" komutu çalıştığında ya da uygulama veritabanını hazırlarken
        /// (Database.Migrate) örnek veri yükleyici otomatik çağrılır.
        /// Yükleyici veritabanı doluysa hiçbir şey yapmaz.
        /// </summary>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder
                    .UseSqlServer(VeritabaniAyarlari.BaglantiCumlesi)
                    .UseSeeding((context, _) =>
                        OrnekVeriYukleyici.Yukle((SanatMerkeziContext)context))
                    .UseAsyncSeeding((context, _, _) =>
                    {
                        OrnekVeriYukleyici.Yukle((SanatMerkeziContext)context);
                        return Task.CompletedTask;
                    });
            }
        }

        /// <summary>
        /// Tabloların ayrıntılı kuralları (sütun uzunlukları, zorunlu alanlar, ilişkiler).
        ///
        /// Tüm kuralları burada alt alta yazmak yerine her tablo için ayrı bir
        /// "Yapilandirma" sınıfı yazdık (Yapilandirmalar klasörü). Bu satır, o klasördeki
        /// IEntityTypeConfiguration arayüzünü uygulayan TÜM sınıfları bulup otomatik uygular.
        /// Yeni bir tablo eklediğimizde buraya dokunmamız gerekmez.
        /// </summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(SanatMerkeziContext).Assembly);
        }
    }
}
