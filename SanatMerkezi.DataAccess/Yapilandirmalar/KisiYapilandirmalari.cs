using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.DataAccess.Yapilandirmalar
{
    /// <summary>
    /// KİŞİ TABLOLARININ ORTAK KURALLARI
    ///
    /// Bu sınıfta 3 OOP kavramı bir arada:
    ///  1) ARAYÜZ (interface): IEntityTypeConfiguration&lt;T&gt; EF Core'un arayüzüdür.
    ///     "Configure metodunu yazacağına söz veriyorum" demektir.
    ///  2) GENERIC + KISIT: "where T : Kisi" -> T sadece Kisi'den türeyen bir sınıf olabilir
    ///     (Sanatci, Ziyaretci, Personel). Bu sayede k.Ad, k.Soyad yazabiliyoruz.
    ///  3) SOYUT SINIF + VIRTUAL: Ad/Soyad kuralları burada BİR KEZ yazılır.
    ///     Alt sınıflar Configure'u ezer, önce base.Configure(...) ile ortak kuralları
    ///     uygular, sonra kendine özel kuralları ekler.
    /// </summary>
    public abstract class KisiYapilandirmasi<T> : IEntityTypeConfiguration<T> where T : Kisi
    {
        public virtual void Configure(EntityTypeBuilder<T> builder)
        {
            builder.HasKey(k => k.Id);

            builder.Property(k => k.Ad)
                   .IsRequired()            // NOT NULL
                   .HasMaxLength(50);       // nvarchar(50)

            builder.Property(k => k.Soyad)
                   .IsRequired()
                   .HasMaxLength(50);
        }
    }

    /// <summary>Sanatcilar tablosu.</summary>
    public class SanatciYapilandirmasi : KisiYapilandirmasi<Sanatci>
    {
        public override void Configure(EntityTypeBuilder<Sanatci> builder)
        {
            base.Configure(builder);                       // Önce ortak kurallar (Ad, Soyad)
            builder.ToTable("Sanatcilar");

            builder.Property(s => s.Uyruk).HasMaxLength(50);
            builder.Property(s => s.Biyografi).HasMaxLength(4000);
        }
    }

    /// <summary>Ziyaretciler tablosu.</summary>
    public class ZiyaretciYapilandirmasi : KisiYapilandirmasi<Ziyaretci>
    {
        public override void Configure(EntityTypeBuilder<Ziyaretci> builder)
        {
            base.Configure(builder);
            builder.ToTable("Ziyaretciler");

            builder.Property(z => z.Telefon).HasMaxLength(20);
            builder.Property(z => z.Email).HasMaxLength(100);
        }
    }

    /// <summary>Personeller tablosu.</summary>
    public class PersonelYapilandirmasi : KisiYapilandirmasi<Personel>
    {
        public override void Configure(EntityTypeBuilder<Personel> builder)
        {
            base.Configure(builder);
            builder.ToTable("Personeller");

            builder.Property(p => p.KullaniciAdi).IsRequired().HasMaxLength(30);
            builder.HasIndex(p => p.KullaniciAdi).IsUnique();   // Aynı kullanıcı adı iki kez olamaz

            // SHA-256 özeti 64 karakterlik onaltılık (hex) metindir.
            builder.Property(p => p.SifreHash).IsRequired().HasMaxLength(64);
        }
    }
}
