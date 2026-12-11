using System.IO;
using DevExpress.XtraGrid;
using DevExpress.XtraPrinting;

namespace SanatMerkezi.UI.Yardimcilar
{
    /// <summary>
    /// TABLOLARI DOSYAYA AKTARMA (Excel / PDF)
    ///
    /// Föydeki isteğe bağlı "rapor / dışa aktarma" maddesi.
    /// Hem liste ekranları (ListeFormuBase) hem de Satış Raporu ekranı bu tek sınıfı kullanır;
    /// aktarma kodu tek yerde (kod tekrarı yok).
    ///
    /// DevExpress tabloyu ekranda göründüğü gibi aktarır: filtre, sıralama, gruplama ve
    /// alt toplamlar da dosyaya geçer.
    /// </summary>
    public static class DisaAktarma
    {
        public static void Excel(GridControl tablo, IWin32Window sahip, string baslik)
            => Aktar(sahip, baslik, "Excel dosyası (*.xlsx)|*.xlsx", "xlsx",
                     dosya => tablo.ExportToXlsx(dosya));

        /// <summary>
        /// PDF: Yatay (landscape) sayfa, üstte başlık ve tarih, altta sayfa numarası.
        /// PrintableComponentLink, bir tabloyu yazdırılabilir belgeye çeviren DevExpress sınıfıdır.
        /// </summary>
        public static void Pdf(GridControl tablo, IWin32Window sahip, string baslik)
            => Aktar(sahip, baslik, "PDF dosyası (*.pdf)|*.pdf", "pdf", dosya =>
            {
                using var sistem = new PrintingSystem();
                using var baglanti = new PrintableComponentLink(sistem)
                {
                    Component = tablo,
                    Landscape = true,
                    Margins = new System.Drawing.Printing.Margins(40, 40, 90, 50)
                };

                // Sayfa üstü: rapor başlığı ve oluşturulma zamanı
                baglanti.CreateMarginalHeaderArea += (gonderen, e) =>
                {
                    e.Graph.DrawString($"Sanat Merkezi Otomasyonu - {baslik}", Color.Black,
                        new RectangleF(0, 8, e.Graph.ClientPageSize.Width, 26), BorderSide.None);
                    e.Graph.DrawString($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}", Color.DimGray,
                        new RectangleF(0, 38, e.Graph.ClientPageSize.Width, 22), BorderSide.None);
                };

                // Sayfa altı: "Sayfa 1 / 3"
                baglanti.CreateMarginalFooterArea += (gonderen, e) =>
                    e.Graph.DrawPageInfo(PageInfo.NumberOfTotal, "Sayfa {0} / {1}", Color.DimGray,
                        new RectangleF(0, 10, e.Graph.ClientPageSize.Width, 18), BorderSide.None);

                baglanti.CreateDocument();
                baglanti.ExportToPdf(dosya);
            });

        /// <summary>Ortak adımlar: dosya adı sor, aktar, sonucu bildir, istenirse dosyayı aç.</summary>
        private static void Aktar(IWin32Window sahip, string baslik, string filtre, string uzanti, Action<string> aktar)
        {
            using var dialog = new SaveFileDialog
            {
                Filter = filtre,
                FileName = $"{baslik} {DateTime.Now:yyyy-MM-dd}.{uzanti}"
            };

            if (dialog.ShowDialog(sahip) != DialogResult.OK)
                return;

            try
            {
                aktar(dialog.FileName);
                if (Mesaj.Onay($"Dosya kaydedildi:\n{dialog.FileName}\n\nŞimdi açılsın mı?", "Dışa Aktarma"))
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dialog.FileName) { UseShellExecute = true });
            }
            catch (IOException)
            {
                Mesaj.Uyari("Dosya yazılamadı. Aynı adlı dosya başka bir programda (ör. Excel) açık olabilir; kapatıp tekrar deneyin.");
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }
    }
}
