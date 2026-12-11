using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.UI.Yardimcilar;
// XtraCharts ile ad çakışmasın diye WinForms türleri açıkça belirtiliyor
using Padding = System.Windows.Forms.Padding;
using Panel = System.Windows.Forms.Panel;

namespace SanatMerkezi.UI.Formlar
{
    /// <summary>
    /// ANA PANEL (gösterge paneli / dashboard)
    ///
    ///  ┌──────────────────────────────────────────────────────────────────┐
    ///  │ Hoş geldin, ...                                       [Yenile]   │
    ///  ├──────┬──────┬──────┬──────┬──────────┬──────────────────────────┤
    ///  │Merkez│ Eser │Sergi │Etkin.│30g bilet │ 30g ciro                 │  özet kutuları
    ///  ├──────┴──────┴──────┴──┬───┴──────────┴──────────────────────────┤
    ///  │ Günlük satış (çubuk)  │ Bilet türleri (halka)                    │
    ///  ├───────────────────────┼──────────────────────────────────────────┤
    ///  │ Merkezlere göre ciro  │ Yaklaşan etkinlikler + doluluk çubuğu    │
    ///  └───────────────────────┴──────────────────────────────────────────┘
    ///
    /// Bütün veri PanelServisi.Hazirla()'dan tek nesne (PanelOzeti) olarak gelir.
    /// Bu form hesap yapmaz; sadece veriyi kutulara, grafiklere ve tabloya dağıtır.
    /// Grafikler DevExpress ChartControl ile çiziliyor.
    /// </summary>
    public class AnaPanelForm : XtraForm
    {
        private readonly PanelServisi _servis = new PanelServisi();

        // Özet kutularındaki değer etiketleri
        private readonly LabelControl lblMerkez = new LabelControl();
        private readonly LabelControl lblEser = new LabelControl();
        private readonly LabelControl lblSergi = new LabelControl();
        private readonly LabelControl lblEtkinlik = new LabelControl();
        private readonly LabelControl lblBilet = new LabelControl();
        private readonly LabelControl lblCiro = new LabelControl();

        // Grafikler
        private readonly ChartControl grafikGunluk = new ChartControl();
        private readonly ChartControl grafikTur = new ChartControl();
        private readonly ChartControl grafikMerkez = new ChartControl();
        private readonly Series seriGunluk = new Series("Satılan bilet", ViewType.Bar);
        private readonly Series seriTur = new Series("Bilet türü", ViewType.Doughnut);
        private readonly Series seriMerkez = new Series("Ciro", ViewType.Bar);

        // Yaklaşan etkinlikler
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
            // ---------- Başlık ----------
            var ust = new PanelControl { Dock = DockStyle.Top, Height = 78, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

            var lblHosgeldin = new LabelControl
            {
                Text = $"Hoş geldin, {Oturum.AktifPersonel?.AdSoyad}",
                Location = new Point(24, 12)
            };
            lblHosgeldin.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);

            var lblTarih = new LabelControl
            {
                Text = $"{DateTime.Today:d MMMM yyyy, dddd} · Satış özetleri son {PanelOzeti.SatisGunSayisi} günü kapsar",
                Location = new Point(26, 50)
            };
            lblTarih.Appearance.ForeColor = Color.DimGray;

            var btnYenile = new SimpleButton
            {
                Text = "Yenile",
                Size = new Size(110, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnYenile.ImageOptions.ImageUri.Uri = "Refresh;Size16x16";
            btnYenile.Click += (gonderen, e) => Yenile();
            ust.Resize += (gonderen, e) => btnYenile.Location = new Point(ust.Width - btnYenile.Width - 24, 20);

            ust.Controls.AddRange(new Control[] { lblHosgeldin, lblTarih, btnYenile });

            // ---------- Özet kutuları (6 sütun, eşit genişlik) ----------
            var kutular = new TableLayoutPanel { Dock = DockStyle.Top, Height = 112, ColumnCount = 6, RowCount = 1, Padding = new Padding(16, 0, 16, 0) };
            for (int i = 0; i < 6; i++)
                kutular.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / 6));

            kutular.Controls.Add(OzetKutusu(lblMerkez, "Merkez", Color.FromArgb(46, 125, 199)), 0, 0);
            kutular.Controls.Add(OzetKutusu(lblEser, "Koleksiyondaki eser", Color.FromArgb(142, 68, 173)), 1, 0);
            kutular.Controls.Add(OzetKutusu(lblSergi, "Açık sergi", Color.FromArgb(39, 174, 96)), 2, 0);
            kutular.Controls.Add(OzetKutusu(lblEtkinlik, "Yaklaşan etkinlik", Color.FromArgb(230, 126, 34)), 3, 0);
            kutular.Controls.Add(OzetKutusu(lblBilet, $"Satılan bilet (son {PanelOzeti.SatisGunSayisi} gün)", Color.FromArgb(22, 160, 133)), 4, 0);
            kutular.Controls.Add(OzetKutusu(lblCiro, $"Ciro (son {PanelOzeti.SatisGunSayisi} gün)", Color.FromArgb(192, 57, 43)), 5, 0);

            // ---------- Gövde: 2 x 2 ----------
            var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(16, 8, 16, 16) };
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            GunlukGrafigiHazirla();
            TurGrafigiHazirla();
            MerkezGrafigiHazirla();
            TabloyuHazirla();

            govde.Controls.Add(Cerceve($"Günlük bilet satışı (son {PanelOzeti.GrafikGunSayisi} gün)", grafikGunluk), 0, 0);
            govde.Controls.Add(Cerceve("Bilet türlerine göre dağılım", grafikTur), 1, 0);
            govde.Controls.Add(Cerceve("Merkezlere göre ciro (₺)", grafikMerkez), 0, 1);
            govde.Controls.Add(Cerceve("Yaklaşan etkinlikler ve doluluk", tablo), 1, 1);

            // Dock sırası: önce dolgu, sonra üsttekiler (sondan eklenen en üste yerleşir)
            Controls.Add(govde);
            Controls.Add(kutular);
            Controls.Add(ust);
        }

        /// <summary>Solunda renkli şerit olan bir özet kutusu.</summary>
        private static Control OzetKutusu(LabelControl lblDeger, string baslik, Color renk)
        {
            var kutu = new PanelControl { Dock = DockStyle.Fill, Margin = new Padding(6, 4, 6, 8) };

            var serit = new Panel { Dock = DockStyle.Left, Width = 6, BackColor = renk };

            lblDeger.Text = "-";
            lblDeger.Location = new Point(20, 12);
            lblDeger.Appearance.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblDeger.Appearance.ForeColor = renk;

            var lblBaslik = new LabelControl { Text = baslik, Location = new Point(22, 64) };
            lblBaslik.Appearance.ForeColor = Color.DimGray;

            kutu.Controls.Add(lblDeger);
            kutu.Controls.Add(lblBaslik);
            kutu.Controls.Add(serit);
            return kutu;
        }

        /// <summary>Başlıklı çerçeve (GroupControl) içine bir grafik ya da tablo yerleştirir.</summary>
        private static Control Cerceve(string baslik, Control icerik)
        {
            var cerceve = new GroupControl { Text = baslik, Dock = DockStyle.Fill, Margin = new Padding(6) };
            icerik.Dock = DockStyle.Fill;
            cerceve.Controls.Add(icerik);
            return cerceve;
        }

        private static void GrafikTemel(ChartControl grafik)
        {
            grafik.BorderOptions.Visibility = DefaultBoolean.False;
            grafik.Legend.Visibility = DefaultBoolean.False;
        }

        /// <summary>Çubuk grafik: her gün kaç bilet satıldı. X ekseni gün, Y ekseni adet.</summary>
        private void GunlukGrafigiHazirla()
        {
            GrafikTemel(grafikGunluk);
            seriGunluk.ArgumentDataMember = nameof(GunlukSatis.GunMetni);
            seriGunluk.ValueDataMembers.AddRange(nameof(GunlukSatis.Adet));
            seriGunluk.ArgumentScaleType = ScaleType.Qualitative;      // günler metin olarak, sırayla
            seriGunluk.LabelsVisibility = DefaultBoolean.True;          // çubukların üstünde sayı
            seriGunluk.ToolTipPointPattern = "{A}: {V} bilet";
            grafikGunluk.Series.Add(seriGunluk);
            grafikGunluk.ToolTipEnabled = DefaultBoolean.True;
        }

        /// <summary>Halka (doughnut) grafik: Tam / Öğrenci / Müzekart oranları.</summary>
        private void TurGrafigiHazirla()
        {
            GrafikTemel(grafikTur);
            grafikTur.Legend.Visibility = DefaultBoolean.True;
            seriTur.ArgumentDataMember = nameof(KategoriDegeri.Ad);
            seriTur.ValueDataMembers.AddRange(nameof(KategoriDegeri.Deger));
            seriTur.LabelsVisibility = DefaultBoolean.True;
            seriTur.Label.TextPattern = "{A}: {V} ({VP:P0})";            // "Öğrenci: 46 (%40)"
            seriTur.LegendTextPattern = "{A}";
            grafikTur.Series.Add(seriTur);
        }

        /// <summary>Yatay çubuk grafik: her merkezin cirosu.</summary>
        private void MerkezGrafigiHazirla()
        {
            GrafikTemel(grafikMerkez);
            seriMerkez.ArgumentDataMember = nameof(KategoriDegeri.Ad);
            seriMerkez.ValueDataMembers.AddRange(nameof(KategoriDegeri.Deger));
            seriMerkez.ArgumentScaleType = ScaleType.Qualitative;
            seriMerkez.LabelsVisibility = DefaultBoolean.True;
            seriMerkez.Label.TextPattern = "{V:N0} ₺";
            grafikMerkez.Series.Add(seriMerkez);

            // Diyagram, seri eklendikten sonra oluşur; Rotated = true çubukları yatay yapar
            if (grafikMerkez.Diagram is XYDiagram diyagram)
                diyagram.Rotated = true;
        }

        /// <summary>Yaklaşan etkinlikler: doluluk yüzdesi ilerleme çubuğu (progress bar) olarak.</summary>
        private void TabloyuHazirla()
        {
            tablo.MainView = gorunum;
            tablo.ViewCollection.Add(gorunum);
            gorunum.GridControl = tablo;
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsView.ShowIndicator = false;
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            gorunum.OptionsDetail.EnableMasterViewMode = false;

            var tarih = gorunum.Columns.AddVisible("Tarih", "Tarih");
            tarih.DisplayFormat.FormatType = FormatType.DateTime;
            tarih.DisplayFormat.FormatString = "dd.MM ddd HH:mm";
            tarih.Width = 100;
            gorunum.Columns.AddVisible("Ad", "Etkinlik").Width = 200;
            gorunum.Columns.AddVisible("Merkez", "Merkez").Width = 130;

            var cubuk = new RepositoryItemProgressBar { ShowTitle = true, PercentView = true, Minimum = 0, Maximum = 100 };
            tablo.RepositoryItems.Add(cubuk);
            var doluluk = gorunum.Columns.AddVisible("Doluluk", "Doluluk");
            doluluk.ColumnEdit = cubuk;
            doluluk.Width = 120;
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

                lblMerkez.Text = ozet.MerkezSayisi.ToString();
                lblEser.Text = ozet.EserSayisi.ToString();
                lblSergi.Text = ozet.AcikSergiSayisi.ToString();
                lblEtkinlik.Text = ozet.YaklasanEtkinlikSayisi.ToString();
                lblBilet.Text = ozet.SonDonemBilet.ToString();
                lblCiro.Text = $"{ozet.SonDonemCiro:N0} ₺";

                seriGunluk.DataSource = ozet.GunlukSatislar;
                seriTur.DataSource = ozet.BiletTurleri;
                seriMerkez.DataSource = ozet.MerkezCirolari;

                // Tabloda göstermek için sade bir liste (anonim tür): doluluk yüzde olarak
                tablo.DataSource = ozet.YaklasanEtkinlikler.Select(e => new
                {
                    e.Tarih,
                    e.Ad,
                    Merkez = e.Merkez?.Ad ?? "",
                    Doluluk = e.Kontenjan == 0 ? 0 : Math.Min(100, e.SatilanBilet * 100 / e.Kontenjan)
                }).ToList();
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
    }
}
