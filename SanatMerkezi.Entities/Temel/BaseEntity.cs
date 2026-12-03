namespace SanatMerkezi.Entities.Temel
{
    /// <summary>
    /// TÜM VARLIKLARIN ATASI (SOYUT SINIF / ABSTRACT CLASS)
    ///
    /// Her tabloda ortak olan alanlar (Id, kayıt tarihi) burada bir kez yazılır,
    /// diğer sınıflar bundan KALITIM alır. Böylece kod tekrarı önlenir.
    ///
    /// "abstract" olduğu için tek başına nesnesi oluşturulamaz:
    ///     new BaseEntity()  -> derleme hatası verir.
    /// Sadece Merkez, Eser, Sergi gibi somut sınıfların ortak atası olarak vardır.
    ///
    /// Ayrıca generic repository'de (IRepository&lt;T&gt; where T : BaseEntity)
    /// "T mutlaka bir varlık olmalı" kısıtı için de bu sınıf kullanılır.
    /// </summary>
    public abstract class BaseEntity
    {
        /// <summary>Birincil anahtar (Primary Key). EF Core "Id" adını otomatik PK kabul eder.</summary>
        public int Id { get; set; }

        /// <summary>Kaydın oluşturulma zamanı. Varsayılan değer nesne oluşturulurken atanır.</summary>
        public DateTime KayitTarihi { get; set; } = DateTime.Now;
    }
}
