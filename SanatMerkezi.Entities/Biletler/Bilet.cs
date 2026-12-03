using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.Entities.Temel;

namespace SanatMerkezi.Entities.Biletler
{
    /// <summary>
    /// BİLET - SOYUT SINIF. PROJENİN EN ÖNEMLİ ÇOK BİÇİMLİLİK ÖRNEĞİ.
    ///
    ///     Bilet (abstract)
    ///       ├── TamBilet       -> taban ücretin tamamı
    ///       ├── OgrenciBilet   -> %50 indirim
    ///       └── MuzeKartBilet  -> ücretsiz
    ///
    /// Her bilet türü fiyatını FARKLI hesaplar. Bunun için if/else ya da switch
    /// yazmak yerine her alt sınıf FiyatHesapla() metodunu kendi kuralıyla
    /// "override" eder. Yeni bir bilet türü (ör. "Engelli Bileti") eklemek
    /// istediğimizde mevcut kodu değiştirmeden sadece yeni bir alt sınıf yazarız.
    /// (Bu, SOLID'deki "Açık/Kapalı Prensibi"dir: genişlemeye açık, değişime kapalı.)
    ///
    /// VERİTABANI: EF Core bu hiyerarşiyi TEK bir "Biletler" tablosunda tutar
    /// (Table-Per-Hierarchy / TPH). Hangi satırın hangi tür olduğunu
    /// "BiletTipi" adlı ayırıcı (discriminator) sütundan anlar.
    /// </summary>
    public abstract class Bilet : BaseEntity
    {
        public int EtkinlikId { get; set; }
        public Etkinlik Etkinlik { get; set; }

        public int ZiyaretciId { get; set; }
        public Ziyaretci Ziyaretci { get; set; }

        public DateTime SatisTarihi { get; set; } = DateTime.Now;

        /// <summary>Satış anında hesaplanan ve kaydedilen fiyat.
        /// (Etkinlik ücreti sonradan değişse bile satılan biletin fiyatı değişmez.)</summary>
        public decimal Fiyat { get; set; }

        /// <summary>Satışı yapan personelin kullanıcı adı.</summary>
        public string SatanPersonel { get; set; }

        /// <summary>Alt sınıfın hangi bilet türü olduğunu söyler. Her alt sınıf kendi değerini döndürür.</summary>
        public abstract BiletTuru Tur { get; }

        /// <summary>Ekranda görünecek tür adı ("Tam", "Öğrenci"...).</summary>
        public abstract string TurAdi { get; }

        /// <summary>
        /// ÇOK BİÇİMLİ METOT: Fiyat hesaplama kuralı her türde farklıdır.
        /// </summary>
        /// <param name="tabanUcret">Etkinliğin tam bilet fiyatı.</param>
        public abstract decimal FiyatHesapla(decimal tabanUcret);

        /// <summary>
        /// "virtual" metot: Alt sınıflar isterse ezebilir (override), istemezse bu hali kullanılır.
        /// "abstract"tan farkı: abstract'ta gövde yoktur ve ezmek zorunludur,
        /// virtual'da gövde vardır ve ezmek isteğe bağlıdır.
        /// </summary>
        public virtual string BiletAciklamasi()
            => $"{TurAdi} bilet - {Fiyat:N2} ₺";
    }
}
