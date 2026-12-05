using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;

namespace SanatMerkezi.DataAccess.Yapilandirmalar
{
    // =====================================================================
    //  TABLO KURALLARI (FLUENT API)
    //
    //  Her sınıf bir tablonun kurallarını belirler: tablo adı, zorunlu alanlar,
    //  metin uzunlukları, para birimi hassasiyeti ve İLİŞKİLER (foreign key).
    //
    //  SİLME DAVRANIŞI - DeleteBehavior.Restrict:
    //  Bir merkeze bağlı sergi varken o merkez silinmeye çalışılırsa veritabanı izin vermez.
    //  Böylece "sahipsiz" kayıt kalmaz. (Varsayılan "Cascade" olsaydı merkez silinince
    //  bütün sergileri, etkinlikleri ve satılmış biletleri de silinirdi; bu tehlikeli.)
    //  Ayrıca SQL Server, aynı tabloya birden fazla yoldan zincirleme silme gelmesine
    //  izin vermez (Merkez -> Etkinlik ve Merkez -> Sergi -> Etkinlik). Restrict bu hatayı da önler.
    // =====================================================================

    /// <summary>Merkezler tablosu.</summary>
    public class MerkezYapilandirmasi : IEntityTypeConfiguration<Merkez>
    {
        public void Configure(EntityTypeBuilder<Merkez> builder)
        {
            builder.ToTable("Merkezler");
            builder.Property(m => m.Ad).IsRequired().HasMaxLength(100);
            builder.HasIndex(m => m.Ad).IsUnique();             // Aynı adlı iki merkez olamaz
            builder.Property(m => m.Adres).HasMaxLength(250);
            builder.Property(m => m.Telefon).HasMaxLength(20);
            builder.Property(m => m.CalismaSaatleri).HasMaxLength(250);
        }
    }

    /// <summary>Eserler tablosu + Eser-Sergi çoka-çok ilişkisi.</summary>
    public class EserYapilandirmasi : IEntityTypeConfiguration<Eser>
    {
        public void Configure(EntityTypeBuilder<Eser> builder)
        {
            builder.ToTable("Eserler");
            builder.Property(e => e.Ad).IsRequired().HasMaxLength(150);
            builder.Property(e => e.Teknik).HasMaxLength(100);
            builder.Property(e => e.Boyut).HasMaxLength(50);
            builder.Property(e => e.Aciklama).HasMaxLength(4000);
            builder.Property(e => e.EnvanterNo).HasMaxLength(30);

            // Görsel: resim dosyasının baytları. varbinary(max) = boyut sınırı olmayan ikili veri.
            builder.Property(e => e.Gorsel).HasColumnType("varbinary(max)");
            // Durum (enum) veritabanında sayı olarak tutulur: 0=Depoda, 1=Sergide, 2=Restorasyonda, 3=Ödünç

            // Sanatci (1) ---- (N) Eser
            builder.HasOne(e => e.Sanatci)
                   .WithMany(s => s.Eserler)
                   .HasForeignKey(e => e.SanatciId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Eser (N) ---- (N) Sergi  -> ara tablo: "SergiEserleri" (EserlerId, SergilerId)
            builder.HasMany(e => e.Sergiler)
                   .WithMany(s => s.Eserler)
                   .UsingEntity(ara => ara.ToTable("SergiEserleri"));
        }
    }

    /// <summary>Sergiler tablosu.</summary>
    public class SergiYapilandirmasi : IEntityTypeConfiguration<Sergi>
    {
        public void Configure(EntityTypeBuilder<Sergi> builder)
        {
            builder.ToTable("Sergiler");
            builder.Property(s => s.Ad).IsRequired().HasMaxLength(150);
            builder.Property(s => s.Aciklama).HasMaxLength(4000);
            // BitisTarihi "DateTime?" olduğu için sütun otomatik olarak NULL kabul eder (kalıcı sergi).

            // Merkez (1) ---- (N) Sergi
            builder.HasOne(s => s.Merkez)
                   .WithMany(m => m.Sergiler)
                   .HasForeignKey(s => s.MerkezId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }

    /// <summary>Etkinlikler tablosu.</summary>
    public class EtkinlikYapilandirmasi : IEntityTypeConfiguration<Etkinlik>
    {
        public void Configure(EntityTypeBuilder<Etkinlik> builder)
        {
            builder.ToTable("Etkinlikler");
            builder.Property(e => e.Ad).IsRequired().HasMaxLength(150);
            builder.Property(e => e.Aciklama).HasMaxLength(4000);

            // Para alanı: toplam 10 basamak, virgülden sonra 2 basamak -> decimal(10,2)
            builder.Property(e => e.Ucret).HasPrecision(10, 2);

            // Merkez (1) ---- (N) Etkinlik
            builder.HasOne(e => e.Merkez)
                   .WithMany(m => m.Etkinlikler)
                   .HasForeignKey(e => e.MerkezId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Sergi (1) ---- (N) Etkinlik  (isteğe bağlı: SergiId boş olabilir)
            builder.HasOne(e => e.Sergi)
                   .WithMany()
                   .HasForeignKey(e => e.SergiId)
                   .IsRequired(false)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }

    /// <summary>
    /// Biletler tablosu - KALITIM HİYERARŞİSİNİN VERİTABANINA EŞLENMESİ (TPH)
    ///
    /// TamBilet, OgrenciBilet, MuzeKartBilet tek tabloda tutulur.
    /// "BiletTipi" sütunu satırın hangi sınıfa ait olduğunu saklar:
    ///     Id | Fiyat | ... | BiletTipi
    ///      1 | 150   | ... | Tam
    ///      2 |  75   | ... | Ogrenci
    /// </summary>
    public class BiletYapilandirmasi : IEntityTypeConfiguration<Bilet>
    {
        public void Configure(EntityTypeBuilder<Bilet> builder)
        {
            builder.ToTable("Biletler");

            builder.HasDiscriminator<string>("BiletTipi")
                   .HasValue<TamBilet>("Tam")
                   .HasValue<OgrenciBilet>("Ogrenci")
                   .HasValue<MuzeKartBilet>("MuzeKart");

            builder.Property("BiletTipi").HasMaxLength(20);

            builder.Property(b => b.Fiyat).HasPrecision(10, 2);
            builder.Property(b => b.SatanPersonel).HasMaxLength(30);

            // Etkinlik (1) ---- (N) Bilet
            builder.HasOne(b => b.Etkinlik)
                   .WithMany(e => e.Biletler)
                   .HasForeignKey(b => b.EtkinlikId)
                   .OnDelete(DeleteBehavior.Restrict);

            // Ziyaretci (1) ---- (N) Bilet
            builder.HasOne(b => b.Ziyaretci)
                   .WithMany(z => z.Biletler)
                   .HasForeignKey(b => b.ZiyaretciId)
                   .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
