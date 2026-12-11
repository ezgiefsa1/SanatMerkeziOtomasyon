using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SanatMerkezi.DataAccess.Context;

namespace SanatMerkezi.Business.YapayZeka
{
    /// <summary>
    /// GOOGLE GEMINI İLE METİN ÜRETME - IYapayZekaServisi ARAYÜZÜNÜN UYGULAMASI
    ///
    /// Föyde önerilen yöntem: bulut yapay zeka API'sini HttpClient ile çağırmak.
    ///
    /// İstek (REST):
    ///   POST https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent
    ///   Başlık: x-goog-api-key: {API anahtarı}
    ///   Gövde:  { "contents": [ { "parts": [ { "text": "istem" } ] } ] }
    /// Yanıt:
    ///   { "candidates": [ { "content": { "parts": [ { "text": "üretilen metin" } ] } } ] }
    ///
    /// GÜVENLİK: API anahtarı kodda DEĞİL, appsettings.json'da ("YapayZeka:ApiAnahtari").
    /// O dosya .gitignore'da olduğu için GitHub'a yüklenmez.
    /// </summary>
    public class GeminiServisi : IYapayZekaServisi
    {
        private const string VarsayilanModel = "gemini-3.8-flash";
        private const string AdresKalibi = "https://generativelanguage.googleapis.com/v1beta/models/{0}:generateContent";

        /// <summary>
        /// HttpClient uygulama boyunca TEK nesne olarak kullanılır (static).
        /// Her istekte yeni HttpClient oluşturmak bağlantıların tükenmesine yol açabilir.
        /// </summary>
        private const int EnFazlaDeneme = 3;

        private static readonly HttpClient Istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };

        private readonly string? _apiAnahtari;
        private readonly string _model;

        public GeminiServisi()
        {
            _apiAnahtari = UygulamaAyarlari.Oku("YapayZeka", "ApiAnahtari");
            string? model = UygulamaAyarlari.Oku("YapayZeka", "Model");
            _model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();
        }

        public string SaglayiciAdi => $"Google Gemini ({_model})";

        public bool HazirMi => !string.IsNullOrWhiteSpace(_apiAnahtari);

        public async Task<string> MetinUretAsync(string istem, bool jsonYanit = false, CancellationToken iptal = default)
        {
            if (!HazirMi)
                throw new YapayZekaException(
                    "Yapay zeka API anahtarı bulunamadı. appsettings.json dosyasındaki " +
                    "\"YapayZeka\" bölümüne \"ApiAnahtari\" değerini yazın.");

            // Sunucu yoğunsa (503) ya da geçici bir sunucu hatası olursa (500) birkaç saniye bekleyip
            // tekrar deniyoruz. Ücretsiz kullanımda Google'ın sunucuları zaman zaman meşgul olabiliyor.
            for (int deneme = 1; ; deneme++)
            {
                using HttpResponseMessage yanit = await IstekGonder(istem, jsonYanit, iptal);
                string govde = await yanit.Content.ReadAsStringAsync(iptal);

                if (yanit.IsSuccessStatusCode)
                    return MetniCikar(govde);

                bool geciciHata = yanit.StatusCode is HttpStatusCode.ServiceUnavailable
                                                   or HttpStatusCode.InternalServerError;
                if (!geciciHata || deneme >= EnFazlaDeneme)
                    throw new YapayZekaException(HataMesaji(yanit.StatusCode, govde));

                await Task.Delay(TimeSpan.FromSeconds(2 * deneme), iptal);   // 2 sn, sonra 4 sn bekle
            }
        }

        /// <summary>Tek bir HTTP isteği gönderir. Ağ hatalarını YapayZekaException'a çevirir.</summary>
        private async Task<HttpResponseMessage> IstekGonder(string istem, bool jsonYanit, CancellationToken iptal)
        {
            // HttpRequestMessage her denemede yeniden oluşturulmalı (aynı nesne iki kez gönderilemez)
            using var istek = new HttpRequestMessage(HttpMethod.Post, string.Format(AdresKalibi, _model))
            {
                Content = JsonContent.Create(IstekGovdesi(istem, jsonYanit))
            };
            istek.Headers.Add("x-goog-api-key", _apiAnahtari!);

            try
            {
                return await Istemci.SendAsync(istek, iptal);
            }
            catch (TaskCanceledException ex) when (!iptal.IsCancellationRequested)
            {
                throw new YapayZekaException("Yapay zeka 60 saniye içinde yanıt vermedi. Tekrar deneyin.", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new YapayZekaException("Yapay zeka servisine bağlanılamadı. İnternet bağlantınızı kontrol edin.", ex);
            }
        }

        /// <summary>
        /// İstek gövdesi. JSON yanıt isteniyorsa "generationConfig.responseMimeType" eklenir;
        /// Gemini bu durumda yanıtı geçerli JSON olarak döndürür.
        /// </summary>
        private static Dictionary<string, object> IstekGovdesi(string istem, bool jsonYanit)
        {
            var govde = new Dictionary<string, object>
            {
                ["contents"] = new[] { new { parts = new[] { new { text = istem } } } }
            };
            if (jsonYanit)
                govde["generationConfig"] = new { responseMimeType = "application/json" };
            return govde;
        }

        /// <summary>Yanıt JSON'undan üretilen metni çıkarır: candidates[0].content.parts[*].text</summary>
        private static string MetniCikar(string json)
        {
            using JsonDocument belge = JsonDocument.Parse(json);

            if (belge.RootElement.TryGetProperty("candidates", out JsonElement adaylar) &&
                adaylar.GetArrayLength() > 0 &&
                adaylar[0].TryGetProperty("content", out JsonElement icerik) &&
                icerik.TryGetProperty("parts", out JsonElement parcalar))
            {
                // Yanıt birden fazla parçaya bölünmüş olabilir; hepsini birleştir.
                string metin = string.Concat(parcalar.EnumerateArray()
                    .Where(p => p.TryGetProperty("text", out _))
                    .Select(p => p.GetProperty("text").GetString()));

                if (!string.IsNullOrWhiteSpace(metin))
                    return metin.Trim();
            }

            throw new YapayZekaException("Yapay zeka boş bir yanıt döndürdü (içerik güvenlik filtresine takılmış olabilir).");
        }

        /// <summary>HTTP hata kodunu kullanıcının anlayacağı Türkçe mesaja çevirir.</summary>
        private string HataMesaji(HttpStatusCode kod, string govde) => kod switch
        {
            HttpStatusCode.BadRequest when govde.Contains("API_KEY_INVALID") =>
                "API anahtarı geçersiz. appsettings.json'daki anahtarı kontrol edin.",
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                "API anahtarı reddedildi. Anahtarın doğru kopyalandığından emin olun.",
            HttpStatusCode.NotFound =>
                $"\"{_model}\" modeli bulunamadı. appsettings.json'daki \"Model\" değerini değiştirin (ör. gemini-3.5-flash-lite).",
            HttpStatusCode.ServiceUnavailable =>
                "Yapay zeka sunucusu şu an çok yoğun (3 kez denendi). Biraz sonra tekrar deneyin " +
                "ya da appsettings.json'daki \"Model\" değerini gemini-3.5-flash-lite yapın.",
            HttpStatusCode.TooManyRequests =>
                "Ücretsiz kullanım sınırına ulaşıldı. Bir dakika bekleyip tekrar deneyin.",
            _ => $"Yapay zeka isteği başarısız oldu (HTTP {(int)kod})."
        };
    }
}
