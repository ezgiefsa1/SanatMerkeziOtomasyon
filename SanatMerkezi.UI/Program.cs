using System.Globalization;
using DevExpress.LookAndFeel;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.UI.Formlar;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI
{
    /// <summary>
    /// UYGULAMANIN BAŞLANGIÇ NOKTASI
    ///
    /// Açılış sırası:
    ///   1. Türkçe kültür ayarı (tarih, para birimi, sıralama Türkçe olsun)
    ///   2. DevExpress görünüm teması
    ///   3. appsettings.json var mı?            -> yoksa açıklayıcı mesaj, çıkış
    ///   4. Veritabanını hazırla (Migrate)       -> bağlanamazsa açıklayıcı mesaj, çıkış
    ///   5. Giriş formu                          -> iptal edilirse çıkış
    ///   6. Ana form
    /// </summary>
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            var turkce = new CultureInfo("tr-TR");
            CultureInfo.DefaultThreadCurrentCulture = turkce;
            CultureInfo.DefaultThreadCurrentUICulture = turkce;
            Thread.CurrentThread.CurrentCulture = turkce;
            Thread.CurrentThread.CurrentUICulture = turkce;

            // DevExpress teması: WXI (Windows 11 görünümü) + tasarım taslağının renk paleti (Yardimcilar/Tema.cs)
            Tema.Uygula();

            // DevExpress'in kendi yazılarını (arama kutusu, Evet/Hayır düğmeleri...) Türkçeleştir
            TurkceYerellestirme.Etkinlestir();

            // Formlarda yakalanmamış bir hata olursa program çökmek yerine anlaşılır bir mesaj gösterir.
            Application.ThreadException += (gonderen, e) => Mesaj.HataGoster(e.Exception);

            if (!SistemServisi.AyarDosyasiVarMi)
            {
                Mesaj.Hata("appsettings.json dosyası bulunamadı.\n\n" +
                           "Çözüm klasöründeki appsettings.example.json dosyasını appsettings.json " +
                           "adıyla kopyalayıp bağlantı cümlesini yazın.");
                return;
            }

            try
            {
                SistemServisi.VeritabaniniHazirla();
            }
            catch (Exception ex)
            {
                Mesaj.Hata("Veritabanına bağlanılamadı. SQL Server LocalDB'nin kurulu olduğundan ve " +
                           "appsettings.json'daki bağlantı cümlesinin doğru olduğundan emin olun.\n\n" +
                           "Ayrıntı: " + ex.Message);
                return;
            }

            using (var giris = new GirisForm())
            {
                if (giris.ShowDialog() != DialogResult.OK)
                    return;     // Kullanıcı giriş yapmadan çıktı
            }

            Application.Run(new AnaForm());
        }
    }
}
