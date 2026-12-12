using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.UI.Formlar.Kayitlar;
using SanatMerkezi.UI.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Gise
{
    /// <summary>
    /// GİŞE / BİLET SATIŞ EKRANI — tasarım taslağındaki düzen
    ///
    ///  Gişe
    ///  Takvimden etkinlik seç, bilet türünü belirle, bileti kes.
    ///  ┌─────────────────────────────────────────┬──────────────────────┐
    ///  │ ◀  Bu hafta · 14–20 Aralık  ▶   [Bugün] │ BİLET KES            │
    ///  │ Pzt   Sal   Çar   Per   Cum   Cmt   Paz │  seçili etkinlik     │
    ///  │ [11:00 Sabah Turu 18/25]  ...           │  ziyaretçi           │
    ///  │                                         │  [Tam][Öğrenci][Mzk] │
    ///  ├─────────────────────────────────────────┤  adet, dolu uyarısı  │
    ///  │ Son satışlar (tablo)                    │  Toplam   150 ₺      │
    ///  │                                         │  [PDF Bilet][Kes]    │
    ///  └─────────────────────────────────────────┴──────────────────────┘
    ///
    /// Satış kuralları (kontenjan, öğrenci/müzekart uygunluğu, geçmiş etkinlik...) BiletServisi'nde.
    /// Bu form sadece seçimleri toplar, servisi çağırır ve sonucu gösterir.
    /// Şeridin Giriş sekmesine Yenile / Bileti İptal Et / PDF Bilet işlemlerini verir (IEkranIslemleri).
    /// </summary>
    public class GiseForm : XtraForm, IEkranIslemleri
    {
        private static readonly string[] GunAdlari = { "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt", "Paz" };

        private readonly EtkinlikServisi _etkinlikServisi = new EtkinlikServisi();
        private readonly ZiyaretciServisi _ziyaretciServisi = new ZiyaretciServisi();
        private readonly BiletServisi _biletServisi = new BiletServisi();

        // Takvim
        private DateTime _haftaBasi;
        private List<Etkinlik> _haftaEtkinlikleri = new();
        private Etkinlik? _seciliEtkinlik;
        private readonly Label lblHafta = new Label();
        private readonly FlowLayoutPanel[] gunSutunlari = new FlowLayoutPanel[7];
        private readonly Label[] gunBasliklari = new Label[7];

        // Bilet kes paneli
        private readonly Label lblEtkinlik = new Label();
        private readonly Label lblEtkinlikAyrinti = new Label();
        private readonly SearchLookUpEdit slkZiyaretci = new SearchLookUpEdit();
        private readonly CheckButton btnTam = new CheckButton();
        private readonly CheckButton btnOgrenci = new CheckButton();
        private readonly CheckButton btnMuzeKart = new CheckButton();
        private readonly SpinEdit spnAdet = new SpinEdit();
        private readonly Panel pnlDoluUyari = new Panel();
        private readonly Label lblToplam = new Label();
        private readonly Label lblFiyatAciklama = new Label();
        private readonly SimpleButton btnBiletKes = new SimpleButton();
        private readonly SimpleButton btnPdf = new SimpleButton();
        private BiletTuru _seciliTur = BiletTuru.Tam;

        // Son kesilen biletler (PDF Bilet düğmesi için)
        private List<BiletBilgisi> _sonKesilenler = new();

        // Son satışlar
        private readonly GridControl tabloSatis = new GridControl();
        private readonly GridView gorunumSatis = new GridView();

        public GiseForm()
        {
            Text = "Gişe";
            ArayuzuOlustur();

            Islemler = new List<EkranIslemi>
            {
                new("Yenile", "Refresh", Yenile, "Gişe"),
                new("PDF Bilet", "ExportToPDF", PdfBilet, "Bilet"),
                new("Bileti İptal Et", "Cancel", BiletIptal, "Bilet")
            };
        }

        public IReadOnlyList<EkranIslemi> Islemler { get; }

        public string SeritSekmesi => "Giriş";

        // ===================================================================
        //  ARAYÜZ
        // ===================================================================

        private void ArayuzuOlustur()
        {
            BackColor = Tema.Zemin;

            var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(24, 16, 24, 16), BackColor = Tema.Zemin };
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 410));
            govde.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Başlık
            var baslik = new Panel { Dock = DockStyle.Fill, Height = 64, BackColor = Tema.Zemin, Margin = new Padding(0, 0, 0, 8) };
            baslik.Controls.Add(new Label { Text = "Gişe", AutoSize = true, Location = new Point(0, 0), Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Tema.Metin });
            baslik.Controls.Add(new Label { Text = "Takvimden etkinlik seç, bilet türünü belirle, bileti kes.", AutoSize = true, Location = new Point(2, 36), Font = new Font("Segoe UI", 10F), ForeColor = Tema.IkincilMetin });
            govde.Controls.Add(baslik, 0, 0);
            govde.SetColumnSpan(baslik, 2);

            // Sol: takvim (üstte) + son satışlar (altta)
            var sol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(0, 0, 16, 0), BackColor = Tema.Zemin };
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 64));
            sol.RowStyles.Add(new RowStyle(SizeType.Percent, 36));
            sol.Controls.Add(Takvim(), 0, 0);
            sol.Controls.Add(SonSatislar(), 0, 1);
            govde.Controls.Add(sol, 0, 1);

            // Sağ: bilet kes
            govde.Controls.Add(BiletKesPaneli(), 1, 1);

            Controls.Add(govde);
        }

        /// <summary>Beyaz, ince çerçeveli kutu (taslaktaki kartlar).</summary>
        private static Panel Kutu(Padding icBosluk)
        {
            var kutu = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart, Padding = icBosluk };
            kutu.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Tema.Cerceve);
                e.Graphics.DrawRectangle(kalem, 0, 0, kutu.Width - 1, kutu.Height - 1);
            };
            kutu.Resize += (gonderen, e) => kutu.Invalidate();
            return kutu;
        }

        // ---------------- Takvim ----------------

        private Control Takvim()
        {
            var kutu = Kutu(new Padding(16, 12, 16, 12));
            kutu.Margin = new Padding(0, 0, 0, 12);

            // Üst satır: ◀  hafta adı  ▶  [Bugün]
            var ust = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Tema.Kart };
            var btnOnceki = new SimpleButton { Text = "◀", Size = new Size(36, 30), Location = new Point(0, 2) };
            btnOnceki.Click += (gonderen, e) => HaftayaGit(_haftaBasi.AddDays(-7));
            lblHafta.AutoSize = true;
            lblHafta.Location = new Point(46, 6);
            lblHafta.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblHafta.ForeColor = Tema.Metin;
            var btnSonraki = new SimpleButton { Text = "▶", Size = new Size(36, 30) };
            btnSonraki.Click += (gonderen, e) => HaftayaGit(_haftaBasi.AddDays(7));
            var btnBugun = new SimpleButton { Text = "Bu hafta", Size = new Size(90, 30) };
            btnBugun.Click += (gonderen, e) => HaftayaGit(DateTime.Today);
            lblHafta.SizeChanged += (gonderen, e) =>
            {
                btnSonraki.Location = new Point(lblHafta.Right + 10, 2);
                btnBugun.Location = new Point(btnSonraki.Right + 10, 2);
            };
            ust.Controls.AddRange(new Control[] { btnOnceki, lblHafta, btnSonraki, btnBugun });

            // 7 gün sütunu: başlık + alt alta etkinlik kartları
            var izgara = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 7, RowCount = 2, BackColor = Tema.Kart };
            izgara.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            izgara.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            for (int i = 0; i < 7; i++)
            {
                izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));

                gunBasliklari[i] = new Label { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Tema.IkincilMetin, TextAlign = ContentAlignment.MiddleLeft };
                izgara.Controls.Add(gunBasliklari[i], i, 0);

                var sutun = new FlowLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    FlowDirection = FlowDirection.TopDown,
                    WrapContents = false,
                    AutoScroll = true,
                    BackColor = Tema.Kart,
                    Margin = new Padding(0, 0, 6, 0)
                };
                // Kartlar sütun genişliğinde olsun
                sutun.Resize += (gonderen, e) =>
                {
                    foreach (Control kart in sutun.Controls)
                        kart.Width = sutun.ClientSize.Width - 6;
                };
                gunSutunlari[i] = sutun;
                izgara.Controls.Add(sutun, i, 1);
            }

            kutu.Controls.Add(izgara);
            kutu.Controls.Add(ust);
            return kutu;
        }

        /// <summary>
        /// Takvimdeki bir etkinlik kartı: saat (kalın), ad, doluluk.
        /// Seçili kart yeşil çerçeveli ve açık yeşil zeminli; dolu etkinliğin doluluğu kiremit renginde;
        /// geçmiş etkinlik soluk ve seçilemez.
        /// </summary>
        private Control EtkinlikKarti(Etkinlik e, int genislik)
        {
            bool secili = _seciliEtkinlik?.Id == e.Id;
            bool dolu = e.KalanYer <= 0;
            bool gecmis = e.Tarih < DateTime.Now;

            var kart = new Panel
            {
                Width = genislik,
                Height = 74,
                BackColor = secili ? Tema.VurguAcik : Tema.Kart,
                Margin = new Padding(0, 0, 0, 8),
                Cursor = gecmis ? Cursors.Default : Cursors.Hand,
                Tag = e
            };
            kart.Paint += (gonderen, pe) =>
            {
                using var kalem = new Pen(secili ? Tema.Vurgu : Tema.Cerceve, secili ? 2 : 1);
                pe.Graphics.DrawRectangle(kalem, secili ? 1 : 0, secili ? 1 : 0, kart.Width - (secili ? 2 : 1), kart.Height - (secili ? 2 : 1));
            };

            Color yazi = gecmis ? Color.FromArgb(0xA9, 0xA4, 0x9A) : Tema.Metin;
            var lblSaat = new Label { Text = e.Tarih.ToString("HH:mm"), AutoSize = true, Location = new Point(8, 6), Font = new Font("Segoe UI", 9F, FontStyle.Bold), ForeColor = yazi, BackColor = Color.Transparent };
            var lblAd = new Label { Text = e.Ad, AutoSize = false, AutoEllipsis = true, Location = new Point(8, 26), Height = 20, Font = new Font("Segoe UI", 9F), ForeColor = yazi, BackColor = Color.Transparent };
            var lblDoluluk = new Label
            {
                Text = e.DolulukMetni + (dolu ? " · dolu" : ""),
                AutoSize = true,
                Location = new Point(8, 48),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = dolu ? Tema.Kiremit : Tema.IkincilMetin,
                BackColor = Color.Transparent
            };
            kart.Resize += (gonderen, ev) => lblAd.Width = kart.Width - 14;
            kart.Controls.AddRange(new Control[] { lblSaat, lblAd, lblDoluluk });

            if (!gecmis)
            {
                // Kartın kendisine ya da içindeki yazılara tıklanınca seç
                foreach (Control c in new Control[] { kart, lblSaat, lblAd, lblDoluluk })
                    c.Click += (gonderen, ev) => EtkinlikSecildi(e);
            }

            return kart;
        }

        // ---------------- Son satışlar ----------------

        private Control SonSatislar()
        {
            var kutu = Kutu(new Padding(16, 10, 16, 12));
            var lbl = new Label { Text = "Son satışlar", Dock = DockStyle.Top, Height = 30, Font = new Font("Segoe UI", 11F, FontStyle.Bold), ForeColor = Tema.Metin };

            tabloSatis.Dock = DockStyle.Fill;
            tabloSatis.MainView = gorunumSatis;
            tabloSatis.ViewCollection.Add(gorunumSatis);
            gorunumSatis.GridControl = tabloSatis;
            gorunumSatis.OptionsBehavior.Editable = false;
            gorunumSatis.OptionsBehavior.AutoPopulateColumns = false;
            gorunumSatis.OptionsView.ShowGroupPanel = false;
            gorunumSatis.OptionsDetail.EnableMasterViewMode = false;
            gorunumSatis.OptionsSelection.EnableAppearanceFocusedCell = false;
            Tema.TabloStili(gorunumSatis);

            var satisTarihi = gorunumSatis.Columns.AddVisible(nameof(Bilet.SatisTarihi), "Satış Zamanı");
            satisTarihi.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            satisTarihi.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            gorunumSatis.Columns.AddVisible("Etkinlik.Ad", "Etkinlik");
            var etkinlikTarihi = gorunumSatis.Columns.AddVisible("Etkinlik.Tarih", "Etkinlik Tarihi");
            etkinlikTarihi.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            etkinlikTarihi.DisplayFormat.FormatString = "dd.MM HH:mm";
            gorunumSatis.Columns.AddVisible("Ziyaretci.AdSoyad", "Ziyaretçi");
            gorunumSatis.Columns.AddVisible(nameof(Bilet.TurAdi), "Tür");      // her alt sınıf kendi adını verir (çok biçimlilik)
            var fiyat = gorunumSatis.Columns.AddVisible(nameof(Bilet.Fiyat), "Fiyat");
            fiyat.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            fiyat.DisplayFormat.FormatString = "N2";
            gorunumSatis.Columns.AddVisible(nameof(Bilet.SatanPersonel), "Satan");

            kutu.Controls.Add(tabloSatis);
            kutu.Controls.Add(lbl);
            return kutu;
        }

        // ---------------- Bilet kes paneli ----------------

        private Control BiletKesPaneli()
        {
            var kutu = Kutu(new Padding(20, 16, 20, 16));
            kutu.AutoScroll = true;

            var yigin = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, BackColor = Tema.Kart };
            yigin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            const int w = 360;

            yigin.Controls.Add(new Label { Text = "Bilet Kes", AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Tema.Metin, Margin = new Padding(0, 0, 0, 10) });

            // Seçili etkinlik özeti (bej kutu)
            var ozet = new Panel { Width = w, Height = 70, BackColor = Tema.Zemin, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(12, 8, 12, 8) };
            lblEtkinlik.AutoSize = false;
            lblEtkinlik.AutoEllipsis = true;
            lblEtkinlik.Dock = DockStyle.Top;
            lblEtkinlik.Height = 24;
            lblEtkinlik.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            lblEtkinlik.ForeColor = Tema.Metin;
            lblEtkinlikAyrinti.Dock = DockStyle.Fill;
            lblEtkinlikAyrinti.Font = new Font("Segoe UI", 9F);
            lblEtkinlikAyrinti.ForeColor = Tema.IkincilMetin;
            ozet.Controls.Add(lblEtkinlikAyrinti);
            ozet.Controls.Add(lblEtkinlik);
            yigin.Controls.Add(ozet);

            // Ziyaretçi
            yigin.Controls.Add(AlanEtiketi("Ziyaretçi"));
            slkZiyaretci.Width = w;
            slkZiyaretci.Properties.DisplayMember = "AdSoyad";
            slkZiyaretci.Properties.ValueMember = "Id";
            slkZiyaretci.Properties.NullText = "Ziyaretçi arayın / seçin";
            slkZiyaretci.Properties.View.OptionsBehavior.AutoPopulateColumns = false;
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.AdSoyad), "Ad Soyad");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.Telefon), "Telefon");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.OgrenciMi), "Öğrenci");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.MuzeKartVarMi), "Müzekart");
            slkZiyaretci.EditValueChanged += (gonderen, e) => ZiyaretciSecildi();
            yigin.Controls.Add(slkZiyaretci);

            var lnkYeni = new LinkLabel { Text = "+ Yeni ziyaretçi kaydı", AutoSize = true, LinkColor = Tema.Vurgu, Margin = new Padding(3, 10, 3, 12) };
            lnkYeni.LinkClicked += (gonderen, e) => YeniZiyaretci();
            yigin.Controls.Add(lnkYeni);

            // Bilet türü: 3 büyük düğme (aynı GroupIndex -> aynı anda sadece biri basılı)
            yigin.Controls.Add(AlanEtiketi("Bilet türü"));
            var turler = new TableLayoutPanel { Width = w, Height = 60, ColumnCount = 3, Margin = new Padding(0, 0, 0, 12), BackColor = Tema.Kart };
            for (int i = 0; i < 3; i++)
                turler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
            TurDugmesi(btnTam, BiletTuru.Tam, turler, 0);
            TurDugmesi(btnOgrenci, BiletTuru.Ogrenci, turler, 1);
            TurDugmesi(btnMuzeKart, BiletTuru.MuzeKart, turler, 2);
            btnTam.Checked = true;
            yigin.Controls.Add(turler);

            // Adet
            yigin.Controls.Add(AlanEtiketi("Adet"));
            spnAdet.Width = w;
            spnAdet.Properties.IsFloatValue = false;
            spnAdet.Properties.MinValue = 1;
            spnAdet.Properties.MaxValue = BiletServisi.TekSeferdeEnFazla;
            spnAdet.Value = 1;
            spnAdet.Margin = new Padding(3, 3, 3, 12);
            spnAdet.EditValueChanged += (gonderen, e) => ToplamiGuncelle();
            yigin.Controls.Add(spnAdet);

            // Kontenjan dolu uyarısı (taslaktaki kiremit renkli kutu)
            pnlDoluUyari.Width = w;
            pnlDoluUyari.Height = 62;
            pnlDoluUyari.BackColor = Color.FromArgb(0xFB, 0xF1, 0xEC);
            pnlDoluUyari.Padding = new Padding(12, 8, 12, 8);
            pnlDoluUyari.Margin = new Padding(0, 0, 0, 12);
            pnlDoluUyari.Visible = false;
            pnlDoluUyari.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = "Kontenjan dolu. Bu etkinlik için bilet kesilemez.\nBaşka bir seans seçin.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(0x8A, 0x3B, 0x1A)
            });
            pnlDoluUyari.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Color.FromArgb(0xE7, 0xC2, 0xB3));
                e.Graphics.DrawRectangle(kalem, 0, 0, pnlDoluUyari.Width - 1, pnlDoluUyari.Height - 1);
            };
            yigin.Controls.Add(pnlDoluUyari);

            // Toplam
            var toplamSatiri = new Panel { Width = w, Height = 52, BackColor = Tema.Kart, Margin = new Padding(0, 4, 0, 0) };
            toplamSatiri.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Tema.ZeminKoyu);
                e.Graphics.DrawLine(kalem, 0, 0, toplamSatiri.Width, 0);
            };
            toplamSatiri.Controls.Add(new Label { Text = "Toplam", AutoSize = true, Location = new Point(0, 18), Font = new Font("Segoe UI", 10.5F), ForeColor = Tema.IkincilMetin });
            lblToplam.AutoSize = false;
            lblToplam.TextAlign = ContentAlignment.MiddleRight;
            lblToplam.Size = new Size(240, 44);
            lblToplam.Location = new Point(w - 240, 6);
            lblToplam.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            lblToplam.ForeColor = Tema.Metin;
            toplamSatiri.Controls.Add(lblToplam);
            yigin.Controls.Add(toplamSatiri);

            lblFiyatAciklama.AutoSize = true;
            lblFiyatAciklama.MaximumSize = new Size(w, 0);
            lblFiyatAciklama.Font = new Font("Segoe UI", 8.5F);
            lblFiyatAciklama.ForeColor = Tema.IkincilMetin;
            lblFiyatAciklama.Margin = new Padding(3, 2, 3, 14);
            yigin.Controls.Add(lblFiyatAciklama);

            // PDF Bilet + Bileti Kes
            var dugmeler = new TableLayoutPanel { Width = w, Height = 50, ColumnCount = 2, BackColor = Tema.Kart, Margin = new Padding(0) };
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));

            btnPdf.Text = "PDF Bilet";
            btnPdf.ImageOptions.ImageUri.Uri = "ExportToPDF;Size16x16";
            btnPdf.Dock = DockStyle.Fill;
            btnPdf.Margin = new Padding(0, 0, 6, 0);
            btnPdf.Click += (gonderen, e) => PdfBilet();

            btnBiletKes.Text = "Bileti Kes";
            btnBiletKes.Dock = DockStyle.Fill;
            btnBiletKes.Margin = new Padding(6, 0, 0, 0);
            btnBiletKes.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnBiletKes.Appearance.ForeColor = Color.White;
            btnBiletKes.Appearance.BackColor = Tema.Vurgu;
            btnBiletKes.Click += (gonderen, e) => BiletKes();

            dugmeler.Controls.Add(btnPdf, 0, 0);
            dugmeler.Controls.Add(btnBiletKes, 1, 0);
            yigin.Controls.Add(dugmeler);

            kutu.Controls.Add(yigin);
            return kutu;
        }

        private static Label AlanEtiketi(string metin)
            => new Label { Text = metin, AutoSize = true, Font = new Font("Segoe UI", 9F), ForeColor = Tema.IkincilMetin, Margin = new Padding(3, 0, 3, 4) };

        /// <summary>
        /// Bilet türü düğmesi. CheckButton: basılı kalabilen düğme. Üçü aynı GroupIndex'te olduğu için
        /// biri basılınca diğerleri bırakılır (radyo düğmesi gibi). Basılı olan, temanın yeşil vurgu rengini alır.
        /// </summary>
        private void TurDugmesi(CheckButton dugme, BiletTuru tur, TableLayoutPanel yer, int sutun)
        {
            dugme.GroupIndex = 1;
            dugme.Dock = DockStyle.Fill;
            dugme.Margin = new Padding(sutun == 0 ? 0 : 4, 0, sutun == 2 ? 0 : 4, 0);
            dugme.AllowHtmlDraw = DevExpress.Utils.DefaultBoolean.True;     // kalın tür adı + küçük fiyat
            dugme.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;    // iki satır: tür, altında fiyat
            dugme.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            dugme.Tag = tur;
            dugme.CheckedChanged += (gonderen, e) =>
            {
                if (dugme.Checked)
                {
                    _seciliTur = tur;
                    ToplamiGuncelle();
                }
            };
            yer.Controls.Add(dugme, sutun, 0);
        }

        // ===================================================================
        //  VERİ
        // ===================================================================

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                _haftaBasi = _etkinlikServisi.SiradakiEtkinlikHaftasi();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
                _haftaBasi = EtkinlikServisi.HaftaninPazartesisi(DateTime.Today);
            }
            Yenile();
        }

        private void Yenile()
        {
            try
            {
                int? seciliId = _seciliEtkinlik?.Id;

                _haftaEtkinlikleri = _etkinlikServisi.HaftaProgrami(_haftaBasi);
                _seciliEtkinlik = seciliId.HasValue
                    ? _haftaEtkinlikleri.FirstOrDefault(x => x.Id == seciliId.Value)
                    : _haftaEtkinlikleri.FirstOrDefault(x => x.Tarih >= DateTime.Now);

                TakvimiCiz();
                ZiyaretcileriYukle();

                tabloSatis.DataSource = _biletServisi.SonSatislar(50);
                PaneliGuncelle();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        private void HaftayaGit(DateTime gun)
        {
            _haftaBasi = EtkinlikServisi.HaftaninPazartesisi(gun);
            _seciliEtkinlik = null;
            Yenile();
        }

        /// <summary>Haftanın 7 gününü başlıklarıyla ve etkinlik kartlarıyla doldurur.</summary>
        private void TakvimiCiz()
        {
            DateTime bitis = _haftaBasi.AddDays(6);
            bool buHafta = _haftaBasi == EtkinlikServisi.HaftaninPazartesisi(DateTime.Today);
            string aralik = _haftaBasi.Month == bitis.Month
                ? $"{_haftaBasi.Day}–{bitis:d MMMM}"
                : $"{_haftaBasi:d MMMM} – {bitis:d MMMM}";
            lblHafta.Text = buHafta ? $"Bu hafta · {aralik}" : $"{aralik} {bitis:yyyy}";

            for (int i = 0; i < 7; i++)
            {
                DateTime gun = _haftaBasi.AddDays(i);
                gunBasliklari[i].Text = $"{GunAdlari[i]} {gun.Day}";
                gunBasliklari[i].ForeColor = gun == DateTime.Today ? Tema.Vurgu : Tema.IkincilMetin;

                FlowLayoutPanel sutun = gunSutunlari[i];
                sutun.SuspendLayout();
                foreach (Control eski in sutun.Controls.Cast<Control>().ToList())
                    eski.Dispose();
                sutun.Controls.Clear();

                foreach (Etkinlik e in _haftaEtkinlikleri.Where(x => x.Tarih.Date == gun))
                    sutun.Controls.Add(EtkinlikKarti(e, sutun.ClientSize.Width - 6));

                sutun.ResumeLayout();
            }
        }

        private void EtkinlikSecildi(Etkinlik e)
        {
            _seciliEtkinlik = e;
            TakvimiCiz();          // seçili kartın görünümü değişsin
            PaneliGuncelle();
        }

        /// <summary>
        /// Başka bir ekrandan (AI Asistan) gelindiğinde etkinliği ve ziyaretçiyi hazır seçer.
        /// Görevliye sadece adedi kontrol edip "Bileti Kes"e basmak kalır.
        /// Sohbetten gelindiğinde ziyaretçi belli değildir (null); o zaman sadece etkinlik seçilir.
        /// </summary>
        public void Hazirla(int etkinlikId, int? ziyaretciId = null)
        {
            try
            {
                Etkinlik etkinlik = _etkinlikServisi.Getir(etkinlikId);
                _haftaBasi = EtkinlikServisi.HaftaninPazartesisi(etkinlik.Tarih);
                _seciliEtkinlik = new Etkinlik { Id = etkinlikId };      // Yenile() bu Id'yi haftanın listesinden seçer
                Yenile();
                if (ziyaretciId.HasValue)
                    slkZiyaretci.EditValue = ziyaretciId.Value;     // tür de ZiyaretciSecildi() ile otomatik seçilir
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        private void ZiyaretcileriYukle()
        {
            object? secili = slkZiyaretci.EditValue;
            slkZiyaretci.Properties.DataSource = _ziyaretciServisi.Listele().OrderBy(z => z.Ad).ToList();
            slkZiyaretci.EditValue = secili;
        }

        /// <summary>Seçili etkinliğin bilgilerini panele yazar; doluysa uyarıyı gösterir ve satışı kapatır.</summary>
        private void PaneliGuncelle()
        {
            Etkinlik? etkinlik = _seciliEtkinlik;
            if (etkinlik == null)
            {
                lblEtkinlik.Text = "Takvimden bir etkinlik seçin";
                lblEtkinlikAyrinti.Text = "";
                pnlDoluUyari.Visible = false;
                btnBiletKes.Enabled = false;
                btnBiletKes.Appearance.BackColor = Color.FromArgb(0xA9, 0xA4, 0x9A);
            }
            else
            {
                bool dolu = etkinlik.KalanYer <= 0;
                lblEtkinlik.Text = etkinlik.Ad;
                lblEtkinlikAyrinti.Text =
                    $"{etkinlik.Tarih:d MMMM dddd · HH:mm} · {etkinlik.Merkez?.Ad}\n" +
                    $"{etkinlik.TurMetni} · Kalan yer: {etkinlik.KalanYer} / {etkinlik.Kontenjan}";
                pnlDoluUyari.Visible = dolu;
                btnBiletKes.Enabled = !dolu;
                btnBiletKes.Appearance.BackColor = dolu ? Color.FromArgb(0xA9, 0xA4, 0x9A) : Tema.Vurgu;
            }
            ToplamiGuncelle();
        }

        /// <summary>
        /// Tür düğmelerindeki fiyatları ve toplam tutarı anında hesaplar.
        /// ÇOK BİÇİMLİLİK: Fabrika seçilen türe göre TamBilet / OgrenciBilet / MuzeKartBilet üretir;
        /// FiyatHesapla() o sınıfın kuralıyla çalışır. Burada if/else ile fiyat hesaplamıyoruz.
        /// </summary>
        private void ToplamiGuncelle()
        {
            decimal ucret = _seciliEtkinlik?.Ucret ?? 0;

            // Her tür düğmesinde o türün fiyatı yazsın
            foreach (CheckButton dugme in new[] { btnTam, btnOgrenci, btnMuzeKart })
            {
                Bilet ornekTur = BiletFabrikasi.Olustur((BiletTuru)dugme.Tag!);
                decimal f = ornekTur.FiyatHesapla(ucret);
                string fiyatMetni = _seciliEtkinlik == null ? "" : f == 0 ? "Ücretsiz" : $"{f:N0} ₺";
                dugme.Text = $"<b>{ornekTur.TurAdi}</b>\n<size=-1>{fiyatMetni}</size>";
            }

            if (_seciliEtkinlik == null || _seciliEtkinlik.KalanYer <= 0)
            {
                lblToplam.Text = "—";
                lblFiyatAciklama.Text = "";
                return;
            }

            Bilet ornek = BiletFabrikasi.Olustur(_seciliTur);
            decimal birim = ornek.FiyatHesapla(_seciliEtkinlik.Ucret);
            int adet = (int)spnAdet.Value;

            lblToplam.Text = birim == 0 ? "0 ₺" : $"{birim * adet:N0} ₺";
            lblFiyatAciklama.Text = $"{adet} × {ornek.TurAdi} bilet. Fiyat {ornek.GetType().Name}.FiyatHesapla() ile hesaplandı; " +
                                    "her bilet türü kendi kuralını uygular.";
        }

        /// <summary>Ziyaretçi seçilince ona uygun bilet türü otomatik önerilir.</summary>
        private void ZiyaretciSecildi()
        {
            if (slkZiyaretci.GetSelectedDataRow() is not Ziyaretci z)
                return;

            CheckButton uygun = z.OgrenciMi ? btnOgrenci : z.MuzeKartVarMi ? btnMuzeKart : btnTam;
            uygun.Checked = true;
        }

        // ===================================================================
        //  İŞLEMLER
        // ===================================================================

        private void BiletKes()
        {
            Etkinlik? etkinlik = _seciliEtkinlik;
            if (etkinlik == null)
                return;

            if (slkZiyaretci.EditValue is not int ziyaretciId)
            {
                Mesaj.Uyari("Lütfen bir ziyaretçi seçin ya da yeni ziyaretçi kaydedin.");
                return;
            }

            try
            {
                int adet = (int)spnAdet.Value;
                List<Bilet> biletler = _biletServisi.BiletSat(etkinlik.Id, ziyaretciId, _seciliTur, adet);

                // PDF Bilet düğmesi için kesilen biletlerin bilgilerini sakla
                string ziyaretciAdi = (slkZiyaretci.GetSelectedDataRow() as Ziyaretci)?.AdSoyad ?? "";
                _sonKesilenler = biletler
                    .Select(b => new BiletBilgisi(b.Id, etkinlik.Ad, etkinlik.Tarih, etkinlik.Merkez?.Ad ?? "", ziyaretciAdi, b.TurAdi, b.Fiyat, b.SatisTarihi))
                    .ToList();

                decimal toplam = biletler.Sum(b => b.Fiyat);
                if (Mesaj.Onay($"{biletler.Count} adet {biletler[0].TurAdi.ToLower()} bilet kesildi.\n" +
                               $"Etkinlik: {etkinlik.Ad}\nToplam: {toplam:N2} ₺\n\nPDF bilet oluşturulsun mu?", "Satış Tamamlandı"))
                    BiletYazdirma.Pdf(_sonKesilenler, this);

                spnAdet.Value = 1;
                Yenile();
            }
            catch (Exception ex)
            {
                // KontenjanDoluException -> "Kontenjan Dolu" başlıklı uyarı
                // DogrulamaException     -> "öğrenci olarak kayıtlı değil" gibi kurallar
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>
        /// PDF bilet: son satışlarda bir bilet seçiliyse onu, değilse bu oturumda en son kesilen biletleri yazdırır.
        /// </summary>
        private void PdfBilet()
        {
            if (gorunumSatis.GetFocusedRow() is Bilet b && tabloSatis.Focused)
            {
                BiletYazdirma.Pdf(new[] { BilgiOlustur(b) }, this);
                return;
            }

            if (_sonKesilenler.Count > 0)
                BiletYazdirma.Pdf(_sonKesilenler, this);
            else if (gorunumSatis.GetFocusedRow() is Bilet secili)
                BiletYazdirma.Pdf(new[] { BilgiOlustur(secili) }, this);
            else
                BiletYazdirma.Pdf(Array.Empty<BiletBilgisi>(), this);
        }

        private static BiletBilgisi BilgiOlustur(Bilet b)
            => new(b.Id, b.Etkinlik?.Ad ?? "", b.Etkinlik?.Tarih ?? b.SatisTarihi, b.Etkinlik?.Merkez?.Ad ?? "",
                   b.Ziyaretci?.AdSoyad ?? "", b.TurAdi, b.Fiyat, b.SatisTarihi);

        private void YeniZiyaretci()
        {
            var yeni = new Ziyaretci();
            using var form = new ZiyaretciDuzenleForm(yeni, _ziyaretciServisi);
            if (form.ShowDialog(this) != DialogResult.OK)
                return;

            ZiyaretcileriYukle();
            slkZiyaretci.EditValue = yeni.Id;      // kaydedilince Id dolar; yeni ziyaretçi seçili gelsin
        }

        private void BiletIptal()
        {
            if (gorunumSatis.GetFocusedRow() is not Bilet bilet)
            {
                Mesaj.Uyari("İptal etmek için \"Son satışlar\" listesinden bir bilet seçin.");
                return;
            }

            if (!Mesaj.Onay($"{bilet.Ziyaretci?.AdSoyad} adına \"{bilet.Etkinlik?.Ad}\" bileti ({bilet.Fiyat:N2} ₺) iptal edilecek. Emin misiniz?",
                            "Bilet İptali"))
                return;

            try
            {
                _biletServisi.BiletIptal(bilet.Id);
                Yenile();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }
    }
}
