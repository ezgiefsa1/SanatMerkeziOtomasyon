using Microsoft.EntityFrameworkCore;
using SanatMerkezi.DataAccess.Context;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>
    /// SİSTEM SERVİSİ - Uygulama açılışında yapılacak işler.
    /// Arayüz (UI) katmanı veritabanına doğrudan dokunmasın diye bu işler de Business'ta.
    /// </summary>
    public static class SistemServisi
    {
        /// <summary>appsettings.json bulunabiliyor mu? (Açılışta kullanıcıya açıklayıcı uyarı vermek için)</summary>
        public static bool AyarDosyasiVarMi => UygulamaAyarlari.DosyayiBul() != null;

        /// <summary>
        /// Eksik migration'lar varsa uygular (veritabanı yoksa oluşturur),
        /// ardından örnek veri yükleyici çalışır (UseSeeding). Veritabanı güncelse hiçbir şey değişmez.
        /// </summary>
        public static void VeritabaniniHazirla()
        {
            using var context = new SanatMerkeziContext();
            context.Database.Migrate();
        }
    }
}