namespace SanatMerkezi.UI.Temel
{
    /// <summary>
    /// Bir ekranın şeride (ribbon) koyduğu tek bir işlem: "Yeni", "Excel'e Aktar", "Kart Görünümü"...
    ///
    /// record: Sadece veri taşıyan, değiştirilemeyen (immutable) küçük bir sınıfın kısa yazımı.
    /// Derleyici yapıcıyı, özellikleri ve eşitlik karşılaştırmasını kendisi üretir.
    /// </summary>
    /// <param name="Baslik">Düğmenin yazısı</param>
    /// <param name="Simge">DevExpress resim galerisindeki simge adı (ör. "Add", "ExportToPDF")</param>
    /// <param name="Calistir">Düğmeye basılınca çalışacak metot</param>
    /// <param name="Grup">Şeritte hangi grubun altında görüneceği (ör. "Kayıt", "Dışa Aktar")</param>
    public record EkranIslemi(string Baslik, string Simge, Action Calistir, string Grup);

    /// <summary>
    /// ŞERİDE İŞLEM VEREN EKRAN — ARAYÜZ (INTERFACE)
    ///
    /// Tasarım taslağındaki gibi ekranların işlemleri (Yeni, Düzenle, Sil, Excel'e Aktar...)
    /// ekranın içinde değil, üstteki şeritte duruyor. Ana form hangi ekranın açık olduğunu bilir
    /// ama o ekranın türünü (MerkezListeForm mu, EserListeForm mu?) bilmek zorunda değildir:
    /// sadece "bu ekran IEkranIslemleri mi?" diye sorar ve Islemler listesini şeride dizer.
    ///
    /// Böylece yeni bir ekran eklediğimizde ana forma dokunmayız; ekran bu arayüzü uygular,
    /// işlemleri kendiliğinden şeride gelir. (Arayüz + çok biçimlilik)
    /// </summary>
    public interface IEkranIslemleri
    {
        /// <summary>Ekranın şeritte görünecek işlemleri (sırasıyla).</summary>
        IReadOnlyList<EkranIslemi> Islemler { get; }

        /// <summary>
        /// İşlemlerin hangi şerit sekmesinde görüneceği. Varsayılan: "Kayıtlar".
        /// (Varsayılan arayüz metodu: uygulayan sınıf ezmezse bu değer kullanılır.)
        /// </summary>
        string SeritSekmesi => "Kayıtlar";
    }
}
