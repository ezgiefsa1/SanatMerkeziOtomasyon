using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.UI.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Raporlar
{
    /// <summary>
    /// SATIŞ RAPORU
    ///
    ///  ┌──────────────────────────────────────────────────────────────────────┐
    ///  │ Başlangıç [..]  Bitiş [..]  [Raporu getir]   [Excel'e] [PDF'e]       │
    ///  ├──────────────────────────────────────────────────────────────────────┤
    ///  │ ▼ Merkez: Göztepe              (merkez toplamı: 23 bilet, 6.400 ₺)  │
    ///  │    Etkinlik | Tarih | Tam | Öğrenci | Müzekart | Toplam | Doluluk | Ciro│
    ///  │ ...                                                                  │
    ///  │ GENEL TOPLAM                         114 bilet         28.950 ₺     │
    ///  └──────────────────────────────────────────────────────────────────────┘
    ///
    /// Veri RaporServisi'nden (Business) gelir. Tablo merkeze göre gruplanır,
    /// her grubun ve tüm raporun toplamları DevExpress özet (summary) özelliğiyle hesaplanır.
    /// Excel ve PDF'e aktarırken gruplar ve toplamlar da dosyaya geçer.
    /// </summary>
    public class SatisRaporuForm : XtraForm, IEkranIslemleri
    {
        private readonly RaporServisi _servis = new RaporServisi();

        private readonly DateEdit dtBaslangic = new DateEdit();
        private readonly DateEdit dtBitis = new DateEdit();
        private readonly GridControl tablo = new GridControl();
        private readonly GridView gorunum = new GridView();

        public SatisRaporuForm()
        {
            Text = "Satış Raporu";
            ArayuzuOlustur();

            // Şeridin "Raporlar" sekmesinde görünecek işlemler (IEkranIslemleri)
            Islemler = new List<EkranIslemi>
            {
                new("Raporu Getir", "Refresh", Getir, "Rapor"),
                new("Excel'e Aktar", "ExportToXLSX", () => DisaAktarma.Excel(tablo, this, RaporBasligi), "Dışa Aktar"),
                new("PDF'e Aktar", "ExportToPDF", () => DisaAktarma.Pdf(tablo, this, RaporBasligi), "Dışa Aktar")
            };
        }

        public IReadOnlyList<EkranIslemi> Islemler { get; }

        public string SeritSekmesi => "Raporlar";

        private void ArayuzuOlustur()
        {
            // ---------- Üst şerit: tarih aralığı ve düğmeler ----------
            var ust = new PanelControl { Dock = DockStyle.Top, Height = 56 };
            int x = 12;

            Control Ekle(Control kontrol, int genislik)
            {
                kontrol.Location = new Point(x, kontrol is LabelControl ? 20 : 14);
                kontrol.Width = genislik;
                if (kontrol is SimpleButton) kontrol.Height = 30;
                ust.Controls.Add(kontrol);
                x += genislik + 8;
                return kontrol;
            }

            dtBaslangic.EditValue = DateTime.Today.AddDays(-30);
            dtBitis.EditValue = DateTime.Today;

            Ekle(new LabelControl { Text = "Başlangıç" }, 80);
            Ekle(dtBaslangic, 150);
            Ekle(new LabelControl { Text = "Bitiş" }, 44);
            Ekle(dtBitis, 150);

            var btnGetir = (SimpleButton)Ekle(new SimpleButton { Text = "Raporu getir" }, 150);
            btnGetir.ImageOptions.ImageUri.Uri = "Refresh;Size16x16";
            btnGetir.Click += (gonderen, e) => Getir();

            // Excel'e / PDF'e Aktar düğmeleri şeridin "Raporlar" sekmesinde (IEkranIslemleri)

            // ---------- Tablo ----------
            tablo.Dock = DockStyle.Fill;
            tablo.MainView = gorunum;
            tablo.ViewCollection.Add(gorunum);
            gorunum.GridControl = tablo;
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsView.ShowFooter = true;                  // en altta genel toplam satırı
            gorunum.OptionsBehavior.AutoExpandAllGroups = true;     // gruplar açık gelsin
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            Tema.TabloStili(gorunum);

            var merkez = Sutun(nameof(EtkinlikSatisOzeti.Merkez), "Merkez");
            merkez.GroupIndex = 0;                                  // merkeze göre grupla

            var etkinlik = Sutun(nameof(EtkinlikSatisOzeti.Etkinlik), "Etkinlik");
            etkinlik.Summary.Add(SummaryItemType.Count, nameof(EtkinlikSatisOzeti.Etkinlik), "{0} etkinlik");

            Sutun(nameof(EtkinlikSatisOzeti.Tur), "Tür");
            var tarih = Sutun(nameof(EtkinlikSatisOzeti.Tarih), "Etkinlik Tarihi");
            tarih.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            tarih.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";

            ToplamliSutun(nameof(EtkinlikSatisOzeti.TamAdet), "Tam", "{0}");
            ToplamliSutun(nameof(EtkinlikSatisOzeti.OgrenciAdet), "Öğrenci", "{0}");
            ToplamliSutun(nameof(EtkinlikSatisOzeti.MuzeKartAdet), "Müzekart", "{0}");
            ToplamliSutun(nameof(EtkinlikSatisOzeti.ToplamBilet), "Toplam Bilet", "{0} bilet");

            var doluluk = Sutun(nameof(EtkinlikSatisOzeti.Doluluk), "Doluluk");
            doluluk.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            doluluk.DisplayFormat.FormatString = "P0";              // 0,75 -> %75

            var ciro = ToplamliSutun(nameof(EtkinlikSatisOzeti.Ciro), "Ciro (₺)", "{0:N2} ₺");
            ciro.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            ciro.DisplayFormat.FormatString = "N2";

            // Grup başlığında merkez toplamı: "Merkez: Göztepe  (23 bilet, 6.400,00 ₺)"
            gorunum.GroupSummary.Add(new GridGroupSummaryItem(SummaryItemType.Sum, nameof(EtkinlikSatisOzeti.ToplamBilet), null, "{0} bilet"));
            gorunum.GroupSummary.Add(new GridGroupSummaryItem(SummaryItemType.Sum, nameof(EtkinlikSatisOzeti.Ciro), null, "{0:N2} ₺"));

            Controls.Add(tablo);
            Controls.Add(ust);
        }

        private GridColumn Sutun(string alan, string baslik) => gorunum.Columns.AddVisible(alan, baslik);

        /// <summary>Altbilgide (footer) genel toplamı gösterilen sayısal sütun.</summary>
        private GridColumn ToplamliSutun(string alan, string baslik, string bicim)
        {
            GridColumn sutun = Sutun(alan, baslik);
            sutun.Summary.Add(SummaryItemType.Sum, alan, bicim);
            return sutun;
        }

        private string RaporBasligi =>
            $"Satış Raporu {dtBaslangic.DateTime:dd.MM.yyyy} - {dtBitis.DateTime:dd.MM.yyyy}";

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Getir();
        }

        private void Getir()
        {
            try
            {
                List<EtkinlikSatisOzeti> veri = _servis.SatisOzeti(dtBaslangic.DateTime, dtBitis.DateTime);
                tablo.DataSource = veri;
                gorunum.BestFitColumns();

                if (veri.Count == 0)
                    Mesaj.Bilgi("Seçilen tarih aralığında satılmış bilet yok.", "Satış Raporu");
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);       // ör. bitiş < başlangıç -> DogrulamaException
            }
        }
    }
}
