namespace SanatMerkezi.Entities.Kisiler
{
    /// <summary>
    /// SANATÇI - Kisi sınıfından KALITIM alır.
    /// Ad, Soyad, Id, KayitTarihi alanlarını yeniden yazmadık; atasından geldi.
    /// Sadece sanatçıya özel alanları ekledik.
    ///
    /// İLİŞKİ: Bir sanatçının birden çok eseri olur (1 - N).
    /// </summary>
    public class Sanatci : Kisi
    {
        public int? DogumYili { get; set; }      // "int?" = boş (null) olabilir
        public int? OlumYili { get; set; }
        public string Uyruk { get; set; }
        public string Biyografi { get; set; }

        /// <summary>
        /// Navigation property (gezinme özelliği): sanatçının eserlerine
        /// sanatci.Eserler diyerek ulaşabiliriz. EF Core ilişkiyi buradan anlar.
        /// </summary>
        public List<Eser> Eserler { get; set; } = new List<Eser>();

        /// <summary>Atadaki soyut metodun sanatçıya özel hali (override).</summary>
        public override string BilgiOzeti()
        {
            string yillar = DogumYili.HasValue
                ? $" ({DogumYili}{(OlumYili.HasValue ? "-" + OlumYili : "")})"
                : "";
            string uyruk = string.IsNullOrWhiteSpace(Uyruk) ? "" : $" - {Uyruk}";
            return $"{AdSoyad}{yillar}{uyruk}";
        }
    }
}
