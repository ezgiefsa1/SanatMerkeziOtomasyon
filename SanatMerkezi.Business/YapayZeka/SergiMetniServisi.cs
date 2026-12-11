using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.Business.YapayZeka
{
    /// <summary>
    /// SERGİ METNİ ÜRETİCİ - Projenin yapay zeka özelliği
    ///
    /// Eserin bilgilerinden (ad, sanatçı, yıl, teknik, boyut) bir istem (prompt) hazırlar,
    /// yapay zekaya gönderir ve müze duvar etiketi tarzında kısa bir Türkçe tanıtım metni alır.
    /// Üretilen metin Eser.Aciklama alanına kaydedilebilir.
    ///
    /// BAĞIMLILIK ENJEKSİYONU (Dependency Injection):
    /// Bu sınıf hangi yapay zekayı kullanacağını kendisi seçmez; yapıcıda (constructor) dışarıdan
    /// bir IYapayZekaServisi alır. Varsayılan GeminiServisi, ama istenirse başka bir uygulama verilebilir:
    ///     new SergiMetniServisi(new GeminiServisi())
    ///     new SergiMetniServisi(new BaskaBirYapayZeka())   // kod değişmeden
    /// </summary>
    public class SergiMetniServisi
    {
        private readonly IYapayZekaServisi _yapayZeka;

        public SergiMetniServisi() : this(new GeminiServisi())
        {
        }

        public SergiMetniServisi(IYapayZekaServisi yapayZeka)
        {
            _yapayZeka = yapayZeka;
        }

        public string SaglayiciAdi => _yapayZeka.SaglayiciAdi;

        public bool HazirMi => _yapayZeka.HazirMi;

        public Task<string> UretAsync(Eser eser, Sanatci? sanatci, CancellationToken iptal = default)
        {
            if (string.IsNullOrWhiteSpace(eser.Ad))
                throw new Istisnalar.DogrulamaException("Sergi metni üretmek için önce eser adını girin.");

            return _yapayZeka.MetinUretAsync(IstemHazirla(eser, sanatci), iptal: iptal);
        }

        /// <summary>
        /// İSTEM (PROMPT) MÜHENDİSLİĞİ
        /// Yapay zekaya ne istediğimizi açıkça söylüyoruz: rol, uzunluk, dil, ton ve
        /// "uydurma" yapmaması. Sadece elimizdeki bilgileri veriyoruz.
        /// </summary>
        public static string IstemHazirla(Eser eser, Sanatci? sanatci)
        {
            var bilgiler = new List<string> { $"Eser adı: {eser.Ad}" };

            if (sanatci != null)
                bilgiler.Add($"Sanatçı: {sanatci.BilgiOzeti()}");     // ör. Courbet için doğum-ölüm yılı ve uyruğu
            if (eser.Yil.HasValue)
                bilgiler.Add($"Yıl: {eser.Yil}");
            if (!string.IsNullOrWhiteSpace(eser.Teknik))
                bilgiler.Add($"Teknik: {eser.Teknik}");
            if (!string.IsNullOrWhiteSpace(eser.Boyut))
                bilgiler.Add($"Boyut: {eser.Boyut}");

            return
                "Bir sanat müzesinde küratörsün. Aşağıdaki eser için sergi salonunda eserin yanına " +
                "asılacak kısa bir tanıtım metni (duvar etiketi metni) yaz.\n\n" +
                "Kurallar:\n" +
                "- Türkçe yaz, 70-110 kelime, tek paragraf.\n" +
                "- Ziyaretçiye hitap eden, sade ve akıcı bir dil kullan.\n" +
                "- Eserin dönemi, tekniği ve sanatçının üslubu hakkında genel bilgi ver.\n" +
                "- Emin olmadığın ayrıntıları (eserin bulunduğu yer, satış fiyatı, kesin tarih ve olaylar) uydurma.\n" +
                "- Başlık, madde işareti veya tırnak kullanma; sadece metni yaz.\n\n" +
                string.Join("\n", bilgiler);
        }
    }
}
