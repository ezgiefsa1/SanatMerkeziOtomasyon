using System.IO;
using DevExpress.XtraPrinting;

namespace SanatMerkezi.UI.Yardimcilar
{
    /// <summary>PDF bilette basılacak bilgiler (bilet nesnesinden ve etkinlikten derlenir).</summary>
    public record BiletBilgisi(
        int No,
        string Etkinlik,
        DateTime Tarih,
        string Merkez,
        string Ziyaretci,
        string Tur,
        decimal Fiyat,
        DateTime SatisZamani);

    /// <summary>
    /// PDF BİLET (tasarım taslağındaki "PDF Bilet" düğmesi)
    ///
    /// DevExpress'in yazdırma sistemiyle (PrintingSystem + Link) her bilet için çerçeveli bir
    /// bilet kartı çizer ve PDF dosyası olarak kaydeder. Bir satışta birden fazla bilet
    /// kesildiyse hepsi aynı PDF'te alt alta yer alır.
    /// </summary>
    public static class BiletYazdirma
    {
        private const float Genislik = 500;
        private const float Yukseklik = 190;
        private const float Aralik = 24;

        public static void Pdf(IReadOnlyList<BiletBilgisi> biletler, IWin32Window sahip)
        {
            if (biletler.Count == 0)
            {
                Mesaj.Uyari("PDF'i oluşturulacak bilet yok. Önce bilet kesin ya da son satışlardan bir bilet seçin.");
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Filter = "PDF dosyası (*.pdf)|*.pdf",
                FileName = biletler.Count == 1 ? $"Bilet_{biletler[0].No}.pdf" : $"Biletler_{biletler[0].No}-{biletler[^1].No}.pdf"
            };
            if (dialog.ShowDialog(sahip) != DialogResult.OK)
                return;

            try
            {
                using var sistem = new PrintingSystem();
                using var baglanti = new Link(sistem) { Margins = new System.Drawing.Printing.Margins(50, 50, 50, 50) };

                // Sayfa içeriği: her bilet için bir kart
                baglanti.CreateDetailArea += (gonderen, e) =>
                {
                    float y = 0;
                    foreach (BiletBilgisi b in biletler)
                    {
                        BiletCiz(e.Graph, b, y);
                        y += Yukseklik + Aralik;
                    }
                };

                baglanti.CreateDocument();
                baglanti.ExportToPdf(dialog.FileName);

                if (Mesaj.Onay($"{biletler.Count} biletlik PDF kaydedildi:\n{dialog.FileName}\n\nŞimdi açılsın mı?", "PDF Bilet"))
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
            catch (IOException)
            {
                Mesaj.Uyari("Dosya yazılamadı. Aynı adlı PDF başka bir programda açık olabilir; kapatıp tekrar deneyin.");
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>Tek bir bilet kartı: solda yeşil şerit, sağda bilgiler, altta fiyat ve bilet no.</summary>
        private static void BiletCiz(BrickGraphics g, BiletBilgisi b, float y)
        {
            // Çerçeve ve sol şerit
            g.DrawRect(new RectangleF(0, y, Genislik, Yukseklik), BorderSide.All, Color.White, Tema.Cerceve);
            g.DrawRect(new RectangleF(0, y, 14, Yukseklik), BorderSide.None, Tema.Vurgu, Tema.Vurgu);

            float x = 30;
            float w = Genislik - 50;

            Yazi(g, "SANAT MERKEZİ · GİRİŞ BİLETİ", Tema.Vurgu, new RectangleF(x, y + 12, w, 18), 9, FontStyle.Bold);
            Yazi(g, b.Etkinlik, Tema.Metin, new RectangleF(x, y + 34, w, 28), 15, FontStyle.Bold);
            Yazi(g, $"{b.Tarih:d MMMM yyyy dddd, HH:mm}", Tema.Metin, new RectangleF(x, y + 66, w, 20), 11, FontStyle.Regular);
            Yazi(g, b.Merkez, Tema.IkincilMetin, new RectangleF(x, y + 88, w, 20), 10, FontStyle.Regular);
            Yazi(g, $"Ziyaretçi: {b.Ziyaretci}", Tema.Metin, new RectangleF(x, y + 116, w, 20), 10, FontStyle.Regular);

            string fiyat = b.Fiyat == 0 ? "Ücretsiz" : $"{b.Fiyat:N2} ₺";
            Yazi(g, $"{b.Tur} · {fiyat}", Tema.Metin, new RectangleF(x, y + 146, w / 2, 26), 13, FontStyle.Bold);
            Yazi(g, $"Bilet No: {b.No:D6}\nSatış: {b.SatisZamani:dd.MM.yyyy HH:mm}", Tema.IkincilMetin,
                 new RectangleF(x + w / 2, y + 140, w / 2, 40), 8.5f, FontStyle.Regular, sagaYasla: true);
        }

        private static void Yazi(BrickGraphics g, string metin, Color renk, RectangleF alan, float punto, FontStyle stil, bool sagaYasla = false)
        {
            g.Font = new Font("Segoe UI", punto, stil);
            g.StringFormat = g.StringFormat.ChangeAlignment(sagaYasla ? TextAlignment.TopRight : TextAlignment.TopLeft);
            g.DrawString(metin, renk, alan, BorderSide.None);
        }
    }
}
