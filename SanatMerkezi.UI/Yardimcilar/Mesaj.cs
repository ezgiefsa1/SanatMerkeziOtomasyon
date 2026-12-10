using DevExpress.XtraEditors;
using SanatMerkezi.Business.Istisnalar;

namespace SanatMerkezi.UI.Yardimcilar
{
    /// <summary>
    /// MESAJ YARDIMCISI - Tüm formlarda aynı görünümde mesaj kutuları.
    /// XtraMessageBox, DevExpress'in temaya uyumlu mesaj kutusudur (standart MessageBox yerine).
    /// </summary>
    public static class Mesaj
    {
        public static void Bilgi(string mesaj, string baslik = "Bilgi")
            => XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void Uyari(string mesaj, string baslik = "Uyarı")
            => XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void Hata(string mesaj, string baslik = "Hata")
            => XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.OK, MessageBoxIcon.Error);

        /// <summary>Evet/Hayır sorusu. "Evet" seçilirse true döner.</summary>
        public static bool Onay(string mesaj, string baslik = "Onay")
            => XtraMessageBox.Show(mesaj, baslik, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

        /// <summary>
        /// HATAYI TÜRÜNE GÖRE GÖSTERİR
        ///
        /// Business katmanındaki özel istisna sınıflarımızın arayüzdeki karşılığı burası.
        /// "switch" ile nesnenin GERÇEK türüne bakıyoruz (tür desen eşleştirmesi / type pattern):
        ///   - Kullanıcının düzeltebileceği hatalar (doğrulama, kontenjan, giriş) -> sarı UYARI
        ///   - Beklenmeyen hatalar                                               -> kırmızı HATA
        ///
        /// SIRA ÖNEMLİ: Özel türler önce, genel türler sonra. DogrulamaException aynı zamanda
        /// bir SanatMerkeziException olduğu için, genel olan önce yazılsaydı özel olanlar
        /// hiçbir zaman çalışmazdı.
        /// </summary>
        public static void HataGoster(Exception ex)
        {
            switch (ex)
            {
                case DogrulamaException:
                    Uyari(ex.Message, "Eksik veya Hatalı Bilgi");
                    break;
                case KontenjanDoluException:
                    Uyari(ex.Message, "Kontenjan Dolu");
                    break;
                case GirisBasarisizException:
                    Uyari(ex.Message, "Giriş Başarısız");
                    break;
                case IliskiliKayitException:
                    Uyari(ex.Message, "Kayıt Silinemez");
                    break;
                case KayitBulunamadiException:
                    Uyari(ex.Message, "Kayıt Bulunamadı");
                    break;
                case SanatMerkezi.Business.YapayZeka.YapayZekaException:
                    Uyari(ex.Message, "Yapay Zeka");
                    break;
                case SanatMerkeziException:
                    Uyari(ex.Message);
                    break;
                case ArgumentException:
                    // Entities'teki kapsülleme kontrolleri (ör. "Ad boş bırakılamaz", "Kontenjan negatif olamaz")
                    Uyari(ex.Message, "Geçersiz Değer");
                    break;
                default:
                    Hata("Beklenmeyen bir hata oluştu:\n\n" + ex.Message);
                    break;
            }
        }
    }
}
