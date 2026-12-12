using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.UI.Yardimcilar;
// XtraCharts ile ad çakışmasın diye WinForms türleri açıkça belirtiliyor
using Padding = System.Windows.Forms.Padding;
using Panel = System.Windows.Forms.Panel;
using Label = System.Windows.Forms.Label;

namespace SanatMerkezi.UI.Formlar
{
    /// <summary>
    /// ANA PANEL (gösterge paneli) — tasarım taslağındaki düzen
    ///
    ///  ┌──────────────────────────────────────────────────────────────────┐
    ///  │ İyi akşamlar, ...                                     [Yenile]   │
    ///  │ 12 Aralık 2026 Cumartesi · 7 merkez                              │
    ///  ├───────────────┬───────────────┬───────────────┬──────────────────┤
    ///  │ Bugün satılan │ Açık sergi    │ Bu hafta      │ Satılan bilet    │  4 kart
    ///  │ bilet         │               │ etkinlik      │ (bu ay)          │
    ///  ├───────────────┴───────────────┴───┬───────────┴──────────────────┤
    ///  │ Merkezlere göre bilet satışı      │ Kontenjanı dolmak üzere      │
    ///  │ (yatay çubuk grafik)              │ (renkli doluluk çubukları)   │
    ///  ├───────────────────────────────────┴──────────────────────────────┤
    ///  │ Bugünkü etkinlikler (tablo)                                      │
    ///  └──────────────────────────────────────────────────────────────────┘
    ///
    /// Bütün veri PanelServisi.Hazirla()'dan tek nesne (PanelOzeti) olarak gelir.
    /// Bu form hesap yapmaz; sadece veriyi kartlara, grafiğe ve tablolara dağıtır.
    /// Renkler Yardimcilar/Tema.cs'den gelir.
    /// </summary>
    public class AnaPanelForm : XtraForm
    {
        private readonly PanelServisi _servis = new PanelServisi();

        private readonly Label lblSelam = new Label();
        private readonly Label lblAltBaslik = new Label();

        // Kartlar: büyük değer + küçük not
        private readonly Label lblBugunDeger = new Label(), lblBugunNot = new Label();
        private readonly Label lblSergiDeger = new Label(), lblSergiNot = new Label();
        private readonly Label lblHaftaDeger = new Label(), lblHaftaNot = new Label();
        private readonly Label lblAyDeger = new Label(), lblAyNot = new Label();

        // Merkezlere göre bilet satışı
        private readonly Label lblMerkezBaslik = new Label();
        private readonly ChartControl grafikMerkez = new ChartControl();
        private readonly Series seriMerkez = new Series("Bilet", ViewType.Bar);

        // Kontenjanı dolmak üzere
        private readonly TableLayoutPanel dolulukListesi = new TableLayoutPanel();

        // Bugünkü etkinlikler
        private readonly Label lblGunBaslik = new Label();
        private readonly GridControl tablo = new GridControl();
        private readonly GridView gorunum = new GridView();

        public AnaPanelForm()
        {
            Text = "Ana Panel";
            ArayuzuOlustur();
        }

        // ===================================================================
        //  ARAYÜZ
        // ===================================================================

        private void ArayuzuOlustur()
        {
            BackColor = Tema.Zemin;

            var govde = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Padding = new Padding(28, 22, 28, 22),
                BackColor = Tema.Zemin
            };
            govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));     // karşılama
            govde.RowStyles.Add(new RowStyle(SizeType.AutoSize));          // kartlar (yazı boyutuna göre)
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 60));      // grafik + doluluk
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 40));      // günün etkinlikleri

            govde.Controls.Add(Karsilama(), 0, 0);
            govde.Controls.Add(Kartlar(), 0, 1);
            govde.Controls.Add(OrtaSatir(), 0, 2);
            govde.Controls.Add(Bolum(lblGunBaslik, "Bugünkü etkinlikler", Tablo()), 0, 3);

            Controls.Add(govde);
        }

        private Control Karsilama()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin };

            lblSelam.AutoSize = true;
            lblSelam.Location = new Point(0, 0);
            lblSelam.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            lblSelam.ForeColor = Tema.Metin;

            lblAltBaslik.AutoSize = true;
            lblAltBaslik.Location = new Point(2, 42);
            lblAltBaslik.Font = new Font("Segoe UI", 10.5F);
            lblAltBaslik.ForeColor = Tema.IkincilMetin;

            var btnYenile = new SimpleButton { Text = "Yenile", Size = new Size(110, 34), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            btnYenile.ImageOptions.ImageUri.Uri = "Refresh;Size16x16";
            btnYenile.Click += (gonderen, e) => Yenile();
            panel.Resize += (gonderen, e) => btnYenile.Location = new Point(panel.Width - btnYenile.Width, 8);

            panel.Controls.AddRange(new Control[] { lblSelam, lblAltBaslik, btnYenile });
            return panel;
        }

        /// <summary>4 eşit genişlikte beyaz kart.</summary>
        private Control Kartlar()
        {
            var satir = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 0, 0, 16), BackColor = Tema.Zemin };
            for (int i = 0; i < 4; i++)
                satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

            satir.Controls.Add(Kart("Bugün satılan bilet", lblBugunDeger, lblBugunNot), 0, 0);
            satir.Controls.Add(Kart("Açık sergi", lblSergiDeger, lblSergiNot), 1, 0);
            satir.Controls.Add(Kart("Bu hafta etkinlik", lblHaftaDeger, lblHaftaNot), 2, 0);
            satir.Controls.Add(Kart("Satılan bilet (bu ay)", lblAyDeger, lblAyNot), 3, 0);
            return satir;
        }

        private static Control Kart(string baslik, Label lblDeger, Label lblNot)
        {
            var kart = CerceveliPanel();
            kart.Dock = DockStyle.Fill;
            kart.AutoSize = true;
            kart.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            kart.Margin = new Padding(0, 0, 16, 0);
            kart.Padding = new Padding(18, 14, 18, 14);

            // Yazılar üst üste "Dock = Top" ile dizilir; ekran ölçeklendirmesinde (%125, %150) kesilmez.
            var lblBaslik = new Label { Text = baslik, AutoSize = true, Dock = DockStyle.Top, Font = new Font("Segoe UI", 10F), ForeColor = Tema.IkincilMetin };

            lblDeger.Text = "-";
            lblDeger.AutoSize = true;
            lblDeger.Dock = DockStyle.Top;
            lblDeger.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblDeger.ForeColor = Tema.Metin;

            lblNot.AutoSize = true;
            lblNot.Dock = DockStyle.Top;
            lblNot.Font = new Font("Segoe UI", 9F);
            lblNot.ForeColor = Tema.IkincilMetin;

            // Dock = Top'ta sondan eklenen en üste yerleşir: önce not, sonra değer, en son başlık
            kart.Controls.Add(lblNot);
            kart.Controls.Add(lblDeger);
            kart.Controls.Add(lblBaslik);
            return kart;
        }

        private Control OrtaSatir()
        {
            var satir = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 4, 0, 16), BackColor = Tema.Zemin };
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

            GrafigiHazirla();
            var sol = Bolum(lblMerkezBaslik, "Merkezlere göre bilet satışı", grafikMerkez);
            sol.Margin = new Padding(0, 0, 16, 0);

            dolulukListesi.Dock = DockStyle.Fill;
            dolulukListesi.ColumnCount = 1;
            dolulukListesi.AutoScroll = true;
            dolulukListesi.BackColor = Tema.Kart;
            var sag = Bolum(new Label(), "Kontenjanı dolmak üzere", dolulukListesi);
            sag.Margin = new Padding(0);

            satir.Controls.Add(sol, 0, 0);
            satir.Controls.Add(sag, 1, 0);
            return satir;
        }

        /// <summary>Beyaz, ince çerçeveli kutu (taslaktaki kart / bölüm görünümü).</summary>
        private static Panel CerceveliPanel()
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart };
            panel.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Tema.Cerceve);
                e.Graphics.DrawRectangle(kalem, 0, 0, panel.Width - 1, panel.Height - 1);
            };
            panel.Resize += (gonderen, e) => panel.Invalidate();
            return panel;
        }

        /// <summary>Başlıklı bölüm: üstte kalın başlık, altında içerik.</summary>
        private static Control Bolum(Label lblBaslik, string baslik, Control icerik)
        {
            var bolum = CerceveliPanel();
            bolum.Padding = new Padding(18, 14, 18, 14);

            lblBaslik.Text = baslik;
            lblBaslik.Dock = DockStyle.Top;
            lblBaslik.Height = 34;
            lblBaslik.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblBaslik.ForeColor = Tema.Metin;

            icerik.Dock = DockStyle.Fill;
            bolum.Controls.Add(icerik);
            bolum.Controls.Add(lblBaslik);
            return bolum;
        }

        /// <summary>Yatay çubuk grafik: her merkezin bu ayki bilet satışı, taslaktaki yeşil renkte.</summary>
        private void GrafigiHazirla()
        {
            grafikMerkez.BorderOptions.Visibility = DefaultBoolean.False;
            grafikMerkez.Legend.Visibility = DefaultBoolean.False;
            grafikMerkez.BackColor = Tema.Kart;
            grafikMerkez.CrosshairEnabled = DefaultBoolean.False;      // fare üstündeyken çizgi ve kutu çıkmasın
            grafikMerkez.ToolTipEnabled = DefaultBoolean.False;

            seriMerkez.ArgumentDataMember = nameof(KategoriDegeri.Ad);
            seriMerkez.ValueDataMembers.AddRange(nameof(KategoriDegeri.Deger));
            seriMerkez.ArgumentScaleType = ScaleType.Qualitative;
            seriMerkez.LabelsVisibility = DefaultBoolean.True;
            seriMerkez.Label.TextPattern = "{V:N0}";
            seriMerkez.Label.TextColor = Tema.Metin;
            seriMerkez.Label.BackColor = Color.Transparent;
            seriMerkez.Label.Border.Visibility = DefaultBoolean.False;
            if (seriMerkez.Label is BarSeriesLabel etiket)
                etiket.Position = BarSeriesLabelPosition.Top;           // sayı çubuğun ucunda dursun
            if (seriMerkez.View is BarSeriesView cubuk)
            {
                cubuk.Color = Tema.Vurgu;
                cubuk.BarWidth = 0.75;
            }
            grafikMerkez.Series.Add(seriMerkez);

            // Diyagram, seri eklendikten sonra oluşur. Rotated = true -> yatay çubuk.
            if (grafikMerkez.Diagram is XYDiagram diyagram)
            {
                diyagram.Rotated = true;
                diyagram.DefaultPane.BackColor = Tema.Kart;
                diyagram.AxisY.Visibility = DefaultBoolean.False;          // sayılar çubuk ucunda yazıyor
                diyagram.AxisY.GridLines.Visible = false;
                diyagram.AxisX.Color = Tema.Cerceve;
                diyagram.AxisX.Label.TextColor = Tema.Metin;
                diyagram.AxisX.Label.ResolveOverlappingOptions.AllowHide = false;   // hiçbir merkez adı gizlenmesin
            }
        }

        private Control Tablo()
        {
            tablo.MainView = gorunum;
            tablo.ViewCollection.Add(gorunum);
            gorunum.GridControl = tablo;
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsView.ShowIndicator = false;
            gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            gorunum.OptionsDetail.EnableMasterViewMode = false;
            gorunum.RowHeight = 30;

            gorunum.Columns.AddVisible(nameof(GunlukEtkinlik.Saat), "Saat").Width = 70;
            gorunum.Columns.AddVisible(nameof(GunlukEtkinlik.Etkinlik), "Etkinlik").Width = 260;
            gorunum.Columns.AddVisible(nameof(GunlukEtkinlik.Tur), "Tür").Width = 110;
            gorunum.Columns.AddVisible(nameof(GunlukEtkinlik.Merkez), "Merkez").Width = 170;
            gorunum.Columns.AddVisible(nameof(GunlukEtkinlik.Doluluk), "Doluluk").Width = 90;
            return tablo;
        }

        // ===================================================================
        //  VERİ
        // ===================================================================

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Yenile();
        }

        private void Yenile()
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                PanelOzeti ozet = _servis.Hazirla();

                // Karşılama: saate göre selam
                int saat = DateTime.Now.Hour;
                string selam = saat < 12 ? "Günaydın" : saat < 18 ? "İyi günler" : "İyi akşamlar";
                lblSelam.Text = $"{selam}, {Oturum.AktifPersonel?.AdSoyad}";
                lblAltBaslik.Text = $"{DateTime.Today:d MMMM yyyy dddd} · {ozet.MerkezSayisi} merkez";

                // Kartlar
                lblBugunDeger.Text = ozet.BugunSatilanBilet.ToString("N0");
                int fark = ozet.BugunSatilanBilet - ozet.DunSatilanBilet;
                lblBugunNot.Text = fark == 0 ? "Dünle aynı" : $"Dünden {(fark > 0 ? "+" : "")}{fark}";
                lblBugunNot.ForeColor = fark > 0 ? Tema.Vurgu : Tema.IkincilMetin;

                lblSergiDeger.Text = ozet.AcikSergi.ToString();
                lblSergiNot.Text = ozet.BuAyBitenSergi > 0 ? $"{ozet.BuAyBitenSergi} tanesi bu ay bitiyor" : "Bu ay biten sergi yok";

                lblHaftaDeger.Text = ozet.BuHaftaEtkinlik.ToString();
                lblHaftaNot.Text = ozet.BuHaftaEtkinlik > 0 ? ozet.BuHaftaTurleri : "Bu hafta etkinlik yok";

                lblAyDeger.Text = ozet.BuAyBilet.ToString("N0");
                lblAyNot.Text = $"Ciro: {ozet.BuAyCiro:N0} ₺";
                lblAyNot.ForeColor = Tema.Vurgu;

                // Merkezlere göre bilet satışı
                lblMerkezBaslik.Text = $"Merkezlere göre bilet satışı · {ozet.AyAdi}";
                seriMerkez.DataSource = ozet.MerkezSatislari;

                // Kontenjanı dolmak üzere
                DolulukListesiniDoldur(ozet.DolmakUzere);

                // Bugünkü etkinlikler
                lblGunBaslik.Text = ozet.EtkinlikGunuBasligi;
                tablo.DataSource = ozet.GununEtkinlikleri;
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);       // hata olsa da panel açılır, değerler "-" kalır
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        /// <summary>
        /// Her satır: etkinlik adı, sağda "satılan/kontenjan", altında renkli çubuk.
        /// Renk doluluğa göre: %100 kiremit (dolu), %75 ve üstü hardal (dolmak üzere), altı yeşil.
        /// </summary>
        private void DolulukListesiniDoldur(List<DolulukSatiri> satirlar)
        {
            dolulukListesi.SuspendLayout();
            dolulukListesi.Controls.Clear();
            dolulukListesi.RowStyles.Clear();
            dolulukListesi.RowCount = satirlar.Count + 1;

            for (int i = 0; i < satirlar.Count; i++)
            {
                dolulukListesi.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
                dolulukListesi.Controls.Add(DolulukSatiriOlustur(satirlar[i]), 0, i);
            }
            dolulukListesi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));     // altta boşluk
            dolulukListesi.ResumeLayout();
        }

        private static Control DolulukSatiriOlustur(DolulukSatiri d)
        {
            Color renk = d.Yuzde >= 100 ? Tema.Kiremit : d.Yuzde >= 75 ? Tema.Hardal : Tema.Vurgu;

            var satir = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart, Margin = new Padding(0) };

            var lblAd = new Label { Text = d.Ad, AutoSize = false, Location = new Point(0, 4), Height = 20, Font = new Font("Segoe UI", 9.5F), ForeColor = Tema.Metin, AutoEllipsis = true };
            var lblMetin = new Label { Text = d.Metin, AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Tema.Metin };
            var iz = new Panel { Location = new Point(0, 28), Height = 8, BackColor = Tema.ZeminKoyu };
            var dolu = new Panel { Location = new Point(0, 0), Height = 8, BackColor = renk };
            iz.Controls.Add(dolu);

            // Genişlikler satırın genişliğine göre her boyut değişiminde yeniden hesaplanır
            satir.Resize += (gonderen, e) =>
            {
                lblMetin.Location = new Point(satir.Width - lblMetin.Width, 4);
                lblAd.Width = Math.Max(0, satir.Width - lblMetin.Width - 8);
                iz.Width = satir.Width;
                dolu.Width = satir.Width * d.Yuzde / 100;
            };

            satir.Controls.AddRange(new Control[] { lblAd, lblMetin, iz });
            return satir;
        }
    }
}
