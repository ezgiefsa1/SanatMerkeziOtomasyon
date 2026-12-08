using SanatMerkezi.Entities.Biletler;

namespace SanatMerkezi.Entities.Kisiler
{
    /// <summary>
    /// ZİYARETÇİ - Kisi sınıfından KALITIM alır.
    /// Gişede bilet alan kişidir.
    ///
    /// İLİŞKİ: Bir ziyaretçinin birden çok bileti olur (1 - N).
    /// </summary>
    public class Ziyaretci : Kisi
    {
        public string Telefon { get; set; }
        public string Email { get; set; }
        public bool OgrenciMi { get; set; }
        public bool MuzeKartVarMi { get; set; }
        public bool BultenAbonesi { get; set; }

        public List<Bilet> Biletler { get; set; } = new List<Bilet>();

        /// <summary>Kaç bilet almış (Biletler listesi yüklendiğinde doğru sonuç verir).</summary>
        public int BiletSayisi => Biletler?.Count ?? 0;

        public override string BilgiOzeti()
        {
            var ozellikler = new List<string>();            // Generic koleksiyon örneği
            if (OgrenciMi) ozellikler.Add("Öğrenci");
            if (MuzeKartVarMi) ozellikler.Add("Müzekart");
            if (BultenAbonesi) ozellikler.Add("Bülten abonesi");

            return ozellikler.Count == 0
                ? AdSoyad
                : $"{AdSoyad} - {string.Join(", ", ozellikler)}";
        }
    }
}
