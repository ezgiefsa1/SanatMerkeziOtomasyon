using System.Linq.Expressions;
using System.Text.RegularExpressions;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Business.Servisler
{
    /// <summary>
    /// MERKEZ SERVİSİ
    /// BaseServis&lt;Merkez&gt;'ten kalıtım alır; Ekle/Sil/Guncelle hazır gelir.
    /// Sadece merkeze özel kuralları (Dogrula) ve mesajları yazar.
    /// </summary>
    public class MerkezServisi : BaseServis<Merkez>
    {
        protected override string KayitTuruAdi => "Merkez";

        protected override string SilmeEngeliMesaji =>
            "Bu merkeze bağlı sergi veya etkinlikler var. Önce onları silin ya da başka bir merkeze taşıyın.";

        protected override void Dogrula(Merkez merkez, List<string> hatalar)
        {
            ZorunluMetin(merkez.Ad, "Merkez adı", 100, hatalar);
            UzunlukKontrol(merkez.Adres, "Adres", 250, hatalar);
            UzunlukKontrol(merkez.CalismaSaatleri, "Çalışma saatleri", 250, hatalar);
            DogrulamaKurallari.TelefonKontrol(merkez.Telefon, hatalar);

            // Aynı adda başka bir merkez var mı? (Kendisi hariç: güncellemede Id'si aynı olan sayılmaz)
            if (!string.IsNullOrWhiteSpace(merkez.Ad))
            {
                string ad = merkez.Ad.Trim();
                bool ayniAdVar = Calistir(repo => repo.VarMi(m => m.Ad == ad && m.Id != merkez.Id));
                if (ayniAdVar)
                    hatalar.Add($"\"{ad}\" adında bir merkez zaten var.");
            }
        }
    }

    /// <summary>SANATÇI SERVİSİ</summary>
    public class SanatciServisi : BaseServis<Sanatci>
    {
        protected override string KayitTuruAdi => "Sanatçı";

        protected override string SilmeEngeliMesaji =>
            "Bu sanatçının koleksiyonda kayıtlı eserleri var. Önce eserlerini silin.";

        protected override void Dogrula(Sanatci sanatci, List<string> hatalar)
        {
            // Ad ve Soyad'ın boş olmaması zaten Kisi sınıfının property'lerinde kontrol ediliyor (kapsülleme).
            UzunlukKontrol(sanatci.Uyruk, "Uyruk", 50, hatalar);
            UzunlukKontrol(sanatci.Biyografi, "Biyografi", 4000, hatalar);

            int buYil = DateTime.Today.Year;

            if (sanatci.DogumYili.HasValue && (sanatci.DogumYili < 1000 || sanatci.DogumYili > buYil))
                hatalar.Add($"Doğum yılı 1000 ile {buYil} arasında olmalıdır.");

            if (sanatci.OlumYili.HasValue && sanatci.OlumYili > buYil)
                hatalar.Add("Ölüm yılı gelecekte olamaz.");

            if (sanatci.DogumYili.HasValue && sanatci.OlumYili.HasValue && sanatci.OlumYili < sanatci.DogumYili)
                hatalar.Add("Ölüm yılı doğum yılından önce olamaz.");
        }
    }

    /// <summary>ZİYARETÇİ SERVİSİ</summary>
    public class ZiyaretciServisi : BaseServis<Ziyaretci>
    {
        protected override string KayitTuruAdi => "Ziyaretçi";

        /// <summary>Listede her ziyaretçinin kaç bilet aldığı görünsün diye biletleri de getir.</summary>
        protected override Expression<Func<Ziyaretci, object>>[] ListeIliskileri =>
            new Expression<Func<Ziyaretci, object>>[] { z => z.Biletler };

        protected override string SilmeEngeliMesaji =>
            "Bu ziyaretçiye satılmış biletler var. Bilet geçmişi korunmak için ziyaretçi silinemez.";

        protected override void Dogrula(Ziyaretci ziyaretci, List<string> hatalar)
        {
            if (string.IsNullOrWhiteSpace(ziyaretci.Telefon) && string.IsNullOrWhiteSpace(ziyaretci.Email))
                hatalar.Add("Telefon veya e-posta bilgilerinden en az biri girilmelidir.");

            DogrulamaKurallari.TelefonKontrol(ziyaretci.Telefon, hatalar);
            DogrulamaKurallari.EmailKontrol(ziyaretci.Email, hatalar);

            if (ziyaretci.BultenAbonesi && string.IsNullOrWhiteSpace(ziyaretci.Email))
                hatalar.Add("Bülten aboneliği için e-posta adresi gereklidir.");
        }

        /// <summary>Gişede ziyaretçi ararken: ad, soyad veya telefonda geçen metne göre.</summary>
        public List<Ziyaretci> Ara(string metin)
        {
            if (string.IsNullOrWhiteSpace(metin))
                return Listele();

            string m = metin.Trim();
            return Calistir(repo => repo.Filtrele(z =>
                z.Ad.Contains(m) || z.Soyad.Contains(m) || (z.Telefon != null && z.Telefon.Contains(m))));
        }
    }

    /// <summary>
    /// Birden fazla serviste kullanılan ortak format kuralları.
    /// static sınıf: nesnesi oluşturulmaz, sadece yardımcı metotlar içerir.
    /// </summary>
    public static class DogrulamaKurallari
    {
        // Düzenli ifade (Regex): "metin @ metin . metin" biçimini kontrol eder.
        private static readonly Regex EmailDeseni = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        public static void EmailKontrol(string? email, List<string> hatalar)
        {
            if (!string.IsNullOrWhiteSpace(email) && !EmailDeseni.IsMatch(email.Trim()))
                hatalar.Add("E-posta adresi geçerli değil (örnek: ad@ornek.com).");
        }

        public static void TelefonKontrol(string? telefon, List<string> hatalar)
        {
            if (string.IsNullOrWhiteSpace(telefon))
                return;

            // Boşluk, parantez, tire gibi karakterleri atıp sadece rakamları sayıyoruz.
            string rakamlar = new string(telefon.Where(char.IsDigit).ToArray());
            if (rakamlar.Length < 10 || rakamlar.Length > 11)
                hatalar.Add("Telefon numarası 10 veya 11 haneli olmalıdır (örnek: 0532 123 45 67).");
        }
    }
}
