using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>
    /// ŞİFRE ÖZETLEME (HASH)
    ///
    /// SHA-256 tek yönlü bir fonksiyondur: "admin123" -> "240be518..." hesaplanabilir,
    /// ama "240be518..."den "admin123"e geri dönülemez. Bu yüzden veritabanı ele geçse
    /// bile şifreler okunamaz. Girişte, yazılan şifrenin özeti alınıp kayıtlı özetle karşılaştırılır.
    /// </summary>
    public static class SifreYardimcisi
    {
        public static string Hashle(string sifre)
        {
            byte[] baytlar = SHA256.HashData(Encoding.UTF8.GetBytes(sifre));
            return Convert.ToHexString(baytlar).ToLowerInvariant();   // 64 karakterlik küçük harfli metin
        }
    }

    /// <summary>
    /// OTURUM - Şu an giriş yapmış personeli tutar.
    ///
    /// static: Uygulamada aynı anda tek bir oturum vardır; her formdan
    /// Oturum.AktifPersonel diyerek erişilir.
    /// KAPSÜLLEME: "private set" sayesinde dışarıdan Oturum.AktifPersonel = ... yazılamaz.
    /// Oturumu sadece GirisServisi açabilir ("internal": sadece bu proje içinden erişilir).
    /// </summary>
    public static class Oturum
    {
        public static Personel? AktifPersonel { get; private set; }

        public static bool AcikMi => AktifPersonel != null;

        public static bool YoneticiMi => AktifPersonel?.Rol == PersonelRolu.Yonetici;

        public static string KullaniciAdi => AktifPersonel?.KullaniciAdi ?? "bilinmiyor";

        internal static void Baslat(Personel personel) => AktifPersonel = personel;

        public static void Kapat() => AktifPersonel = null;
    }

    /// <summary>GİRİŞ SERVİSİ - Kullanıcı adı ve şifreyi kontrol eder, oturumu açar.</summary>
    public class GirisServisi
    {
        public Personel GirisYap(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
                throw new DogrulamaException("Kullanıcı adı ve şifre boş bırakılamaz.");

            string ad = kullaniciAdi.Trim();
            string ozet = SifreYardimcisi.Hashle(sifre);

            using var context = new SanatMerkeziContext();
            Personel? personel = context.Personeller
                                        .AsNoTracking()
                                        .FirstOrDefault(p => p.KullaniciAdi == ad);

            // Kullanıcı yoksa da şifre yanlışsa da AYNI mesaj (güvenlik).
            if (personel == null || personel.SifreHash != ozet)
                throw new GirisBasarisizException("Kullanıcı adı veya şifre hatalı.");

            if (!personel.AktifMi)
                throw new GirisBasarisizException("Bu hesap pasif durumda. Yöneticinize başvurun.");

            Oturum.Baslat(personel);
            return personel;
        }

        public void CikisYap() => Oturum.Kapat();
    }
}