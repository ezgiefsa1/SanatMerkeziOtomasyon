namespace SanatMerkezi.Business.Istisnalar
{
    // =====================================================================
    //  ÖZEL İSTİSNA (EXCEPTION) SINIFLARI
    //
    //  .NET'in hazır Exception sınıfından KALITIM alarak kendi hata türlerimizi
    //  oluşturuyoruz. Neden?
    //   - Arayüz (UI), hatanın TÜRÜNE göre farklı davranabilir:
    //       catch (DogrulamaException)      -> sarı uyarı: "Şu alanları düzeltin"
    //       catch (KontenjanDoluException)  -> "Kontenjan dolu" uyarısı
    //       catch (Exception)               -> beklenmeyen hata, kırmızı mesaj
    //   - Hata mesajı kullanıcıya gösterilecek kadar anlaşılır yazılır.
    //
    //  HİYERARŞİ:
    //     Exception (.NET)
    //       └── SanatMerkeziException          (projemizin tüm iş hatalarının atası)
    //             ├── DogrulamaException       (girilen veri kurallara uymuyor)
    //             ├── KayitBulunamadiException (Id'si verilen kayıt yok)
    //             ├── IliskiliKayitException   (bağlı kaydı olduğu için silinemez)
    //             ├── KontenjanDoluException   (etkinliğin kontenjanı dolu)
    //             └── GirisBasarisizException  (kullanıcı adı veya şifre hatalı)
    //
    //  Arayüz tek bir "catch (SanatMerkeziException)" ile bunların hepsini
    //  yakalayabilir. Bu da çok biçimliliğin hata yönetimindeki karşılığıdır.
    // =====================================================================

    /// <summary>Projeye ait tüm iş kuralı hatalarının ortak atası.</summary>
    public class SanatMerkeziException : Exception
    {
        public SanatMerkeziException(string mesaj) : base(mesaj)
        {
        }

        public SanatMerkeziException(string mesaj, Exception icHata) : base(mesaj, icHata)
        {
        }
    }

    /// <summary>
    /// Kullanıcının girdiği veri kurallara uymadığında fırlatılır.
    /// Birden fazla hata aynı anda toplanır; kullanıcı hepsini tek mesajda görür:
    ///     • Merkez adı boş bırakılamaz.
    ///     • Bitiş tarihi başlangıç tarihinden önce olamaz.
    /// </summary>
    public class DogrulamaException : SanatMerkeziException
    {
        /// <summary>Tüm hata mesajları. Dışarıdan sadece okunabilir (IReadOnlyList).</summary>
        public IReadOnlyList<string> Hatalar { get; }

        public DogrulamaException(IEnumerable<string> hatalar)
            : base(MesajOlustur(hatalar))
        {
            Hatalar = hatalar.ToList();
        }

        public DogrulamaException(string hata) : this(new[] { hata })
        {
        }

        private static string MesajOlustur(IEnumerable<string> hatalar)
            => "Lütfen aşağıdaki alanları kontrol edin:" + Environment.NewLine +
               string.Join(Environment.NewLine, hatalar.Select(h => "• " + h));
    }

    /// <summary>Id'si verilen kayıt veritabanında bulunamadığında fırlatılır.</summary>
    public class KayitBulunamadiException : SanatMerkeziException
    {
        public KayitBulunamadiException(string kayitTuru, int id)
            : base($"{kayitTuru} bulunamadı (Id: {id}). Kayıt silinmiş olabilir, listeyi yenileyin.")
        {
        }
    }

    /// <summary>
    /// Silinmek istenen kayda bağlı başka kayıtlar varsa fırlatılır.
    /// Örnek: Sergileri olan bir merkez silinemez (veritabanındaki Restrict kuralı).
    /// </summary>
    public class IliskiliKayitException : SanatMerkeziException
    {
        public IliskiliKayitException(string mesaj, Exception icHata) : base(mesaj, icHata)
        {
        }
    }

    /// <summary>
    /// Kontenjanı dolmuş bir etkinliğe bilet satılmak istendiğinde fırlatılır.
    /// Hata nesnesi, ekranda gösterilebilecek ayrıntıları da taşır.
    /// </summary>
    public class KontenjanDoluException : SanatMerkeziException
    {
        public string EtkinlikAdi { get; }
        public int Kontenjan { get; }
        public int KalanYer { get; }

        public KontenjanDoluException(string etkinlikAdi, int kontenjan, int kalanYer, int istenenAdet)
            : base(kalanYer <= 0
                ? $"\"{etkinlikAdi}\" etkinliğinin kontenjanı dolu ({kontenjan}/{kontenjan}). Bilet satılamaz."
                : $"\"{etkinlikAdi}\" etkinliğinde yalnızca {kalanYer} yer kaldı, {istenenAdet} bilet satılamaz.")
        {
            EtkinlikAdi = etkinlikAdi;
            Kontenjan = kontenjan;
            KalanYer = kalanYer;
        }
    }

    /// <summary>
    /// Kullanıcı adı veya şifre yanlış girildiğinde fırlatılır.
    /// GÜVENLİK: Mesaj, hangisinin yanlış olduğunu söylemez. "Böyle bir kullanıcı yok"
    /// deseydik, kötü niyetli biri hangi kullanıcı adlarının var olduğunu öğrenebilirdi.
    /// </summary>
    public class GirisBasarisizException : SanatMerkeziException
    {
        public GirisBasarisizException(string mesaj) : base(mesaj)
        {
        }
    }
}
