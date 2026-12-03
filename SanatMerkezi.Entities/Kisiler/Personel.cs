using SanatMerkezi.Entities.Enumlar;

namespace SanatMerkezi.Entities.Kisiler
{
    /// <summary>
    /// PERSONEL - Kisi sınıfından KALITIM alır.
    /// Uygulamaya giriş yapan çalışanlar.
    ///
    /// GÜVENLİK NOTU: Şifre veritabanında AÇIK METİN olarak tutulmaz.
    /// SHA-256 ile özeti (hash) alınıp SifreHash alanında saklanır.
    /// Girişte kullanıcının yazdığı şifrenin özeti alınıp bu değerle karşılaştırılır.
    /// </summary>
    public class Personel : Kisi
    {
        public string KullaniciAdi { get; set; }
        public string SifreHash { get; set; }
        public PersonelRolu Rol { get; set; } = PersonelRolu.GiseGorevlisi;
        public bool AktifMi { get; set; } = true;

        public override string BilgiOzeti()
        {
            string rol = Rol == PersonelRolu.Yonetici ? "Yönetici" : "Gişe Görevlisi";
            return $"{AdSoyad} ({KullaniciAdi}) - {rol}";
        }
    }
}
