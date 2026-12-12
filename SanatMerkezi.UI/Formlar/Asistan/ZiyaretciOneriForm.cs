using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.YapayZeka;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.UI.Formlar.Gise;
using SanatMerkezi.UI.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Asistan
{
    /// <summary>
    /// ZİYARETÇİYE ÖZEL ETKİNLİK ÖNERİSİ (AI Asistan'ın ikinci ekranı)
    ///
    ///  ┌───────────────────────────────────────────────────────────────┐
    ///  │ Ziyaretçi: [ arama kutusu ]   [ Yapay zekaya sor ]              │
    ///  ├──────────────────────┬────────────────────────────────────────┤
    ///  │ Ziyaretçi profili    │ Yapay zekanın önerileri (tablo)        │
    ///  │ Daha önce katıldığı  │  #, tarih, etkinlik, fiyat, NEDEN      │
    ///  │ etkinlikler (tablo)  ├────────────────────────────────────────┤
    ///  │                      │ Genel yorum   [Seçili etkinliğe bilet] │
    ///  └──────────────────────┴────────────────────────────────────────┘
    ///
    /// AI Asistan sohbet ekranındaki "Ziyaretçiye öneri" çipinden ya da şeritteki düğmeden açılır.
    /// Asıl iş EtkinlikOneriServisi'nde (Business). Bu form sadece seçimi alır,
    /// servisi await ile çağırır ve sonucu gösterir.
    /// </summary>
    public class ZiyaretciOneriForm : XtraForm, IEkranIslemleri
    {
        private readonly ZiyaretciServisi _ziyaretciServisi = new ZiyaretciServisi();
        private readonly EtkinlikOneriServisi _oneriServisi = new EtkinlikOneriServisi();

        // Üst
        private readonly SearchLookUpEdit slkZiyaretci = new SearchLookUpEdit();
        private readonly SimpleButton btnSor = new SimpleButton();
        private readonly LabelControl lblSaglayici = new LabelControl();

        // Sol
        private readonly LabelControl lblProfil = new LabelControl();
        private readonly GridControl tabloGecmis = new GridControl();
        private readonly GridView gorunumGecmis = new GridView();

        // Orta
        private readonly GridControl tabloOneri = new GridControl();
        private readonly GridView gorunumOneri = new GridView();
        private readonly LabelControl lblYorum = new LabelControl();
        private readonly SimpleButton btnBiletKes = new SimpleButton();

        public ZiyaretciOneriForm()
        {
            Text = "Ziyaretçiye Öneri";
            ArayuzuOlustur();
        }

        // Şeritte "Yapay Zeka" sekmesi seçili gelsin; bu ekranın ek bir işlemi yok.
        public IReadOnlyList<EkranIslemi> Islemler { get; } = new List<EkranIslemi>();

        public string SeritSekmesi => "Yapay Zeka";

        private Ziyaretci? SeciliZiyaretci => slkZiyaretci.GetSelectedDataRow() as Ziyaretci;

        private EtkinlikOnerisi? SeciliOneri => gorunumOneri.GetFocusedRow() as EtkinlikOnerisi;

        // ===================================================================
        //  ARAYÜZ
        // ===================================================================

        private void ArayuzuOlustur()
        {
            // ---------- Üst şerit ----------
            var ust = new PanelControl { Dock = DockStyle.Top, Height = 64 };

            var lblZiyaretci = new LabelControl { Text = "Ziyaretçi", Location = new Point(16, 22) };
            lblZiyaretci.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            slkZiyaretci.Location = new Point(96, 18);
            slkZiyaretci.Width = 340;
            slkZiyaretci.Properties.DisplayMember = "AdSoyad";
            slkZiyaretci.Properties.ValueMember = "Id";
            slkZiyaretci.Properties.NullText = "Ziyaretçi arayın / seçin";
            slkZiyaretci.Properties.View.OptionsBehavior.AutoPopulateColumns = false;
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.AdSoyad), "Ad Soyad");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.OgrenciMi), "Öğrenci");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.MuzeKartVarMi), "Müzekart");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.BiletSayisi), "Bilet");
            slkZiyaretci.EditValueChanged += (gonderen, e) => ZiyaretciSecildi();

            btnSor.Text = "Yapay zekaya sor";
            btnSor.Location = new Point(452, 12);
            btnSor.Size = new Size(210, 40);
            btnSor.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnSor.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default
                .GetSvgImage("svgimages/icon%20builder/business_idea.svg");
            btnSor.ImageOptions.SvgImageSize = new Size(20, 20);
            btnSor.Enabled = false;
            btnSor.Click += async (gonderen, e) => await OneriAl();

            lblSaglayici.Location = new Point(680, 16);
            lblSaglayici.AutoSizeMode = LabelAutoSizeMode.Vertical;
            lblSaglayici.Width = 460;
            lblSaglayici.Appearance.ForeColor = Color.DimGray;
            lblSaglayici.Text = $"Model: {_oneriServisi.SaglayiciAdi}\n" +
                                "Yapay zekaya ziyaretçinin adı ve iletişim bilgileri gönderilmez.";

            ust.Controls.AddRange(new Control[] { lblZiyaretci, slkZiyaretci, btnSor, lblSaglayici });

            // ---------- Sol: ziyaretçi profili + geçmiş ----------
            var sol = new GroupControl { Text = "Ziyaretçi", Dock = DockStyle.Left, Width = 380 };

            lblProfil.Dock = DockStyle.Top;
            lblProfil.AutoSizeMode = LabelAutoSizeMode.Vertical;
            lblProfil.Padding = new Padding(8);
            lblProfil.Appearance.Font = new Font("Segoe UI", 10F);
            lblProfil.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            var lblGecmis = new LabelControl
            {
                Text = "Daha önce bilet aldığı etkinlikler",
                Dock = DockStyle.Top,
                Padding = new Padding(8, 4, 0, 4)
            };
            lblGecmis.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

            Tablo(tabloGecmis, gorunumGecmis);
            TarihSutunu(gorunumGecmis, "Etkinlik.Tarih", "Tarih", "dd.MM.yyyy");
            gorunumGecmis.Columns.AddVisible("Etkinlik.Ad", "Etkinlik");
            gorunumGecmis.Columns.AddVisible("Etkinlik.TurMetni", "Tür");

            // Dock sırası: önce Fill, sonra üsttekiler (sondan eklenen en üste yerleşir)
            sol.Controls.Add(tabloGecmis);
            sol.Controls.Add(lblGecmis);
            sol.Controls.Add(lblProfil);

            // ---------- Orta: öneriler ----------
            var orta = new GroupControl { Text = "Yapay zekanın önerileri", Dock = DockStyle.Fill };

            Tablo(tabloOneri, gorunumOneri);
            var sira = gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.Sira), "#");
            sira.Width = 30;
            TarihSutunu(gorunumOneri, nameof(EtkinlikOnerisi.Tarih), "Tarih", "dd.MM ddd HH:mm").Width = 110;
            gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.EtkinlikAdi), "Etkinlik").Width = 200;
            gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.Tur), "Tür").Width = 90;
            gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.MerkezAdi), "Merkez").Width = 140;
            var fiyat = gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.ZiyaretciFiyati), "Fiyat");
            fiyat.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            fiyat.DisplayFormat.FormatString = "N2";
            fiyat.Width = 70;
            gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.BiletTuruMetni), "Bilet").Width = 70;
            gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.KalanYer), "Kalan").Width = 50;

            // "Neden" sütunu uzun metin: satır içinde alt satıra kaysın, satır yüksekliği metne göre artsın
            var neden = gorunumOneri.Columns.AddVisible(nameof(EtkinlikOnerisi.Neden), "Neden bu etkinlik?");
            var cokSatirli = new RepositoryItemMemoEdit { WordWrap = true };
            tabloOneri.RepositoryItems.Add(cokSatirli);
            neden.ColumnEdit = cokSatirli;
            neden.Width = 380;
            gorunumOneri.OptionsView.RowAutoHeight = true;
            gorunumOneri.OptionsView.ColumnAutoWidth = true;
            gorunumOneri.FocusedRowChanged += (gonderen, e) => btnBiletKes.Enabled = SeciliOneri != null;

            var alt = new PanelControl { Dock = DockStyle.Bottom, Height = 96 };

            lblYorum.Dock = DockStyle.Fill;
            lblYorum.AutoSizeMode = LabelAutoSizeMode.None;
            lblYorum.Padding = new Padding(10);
            lblYorum.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Italic);
            lblYorum.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            lblYorum.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

            btnBiletKes.Text = "Seçili etkinliğe bilet kes →";
            btnBiletKes.Dock = DockStyle.Right;
            btnBiletKes.Width = 230;
            btnBiletKes.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnBiletKes.Enabled = false;
            btnBiletKes.Click += (gonderen, e) => GiseyeGit();

            alt.Controls.Add(lblYorum);
            alt.Controls.Add(btnBiletKes);

            orta.Controls.Add(tabloOneri);
            orta.Controls.Add(alt);

            // Form: önce dolgu, sonra sol, sonra üst
            Controls.Add(orta);
            Controls.Add(sol);
            Controls.Add(ust);

            BosDurum();
        }

        private static void Tablo(GridControl tablo, GridView gorunum)
        {
            tablo.Dock = DockStyle.Fill;
            tablo.MainView = gorunum;
            tablo.ViewCollection.Add(gorunum);
            gorunum.GridControl = tablo;
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsDetail.EnableMasterViewMode = false;
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        }

        private static DevExpress.XtraGrid.Columns.GridColumn TarihSutunu(GridView gorunum, string alan, string baslik, string bicim)
        {
            var sutun = gorunum.Columns.AddVisible(alan, baslik);
            sutun.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            sutun.DisplayFormat.FormatString = bicim;
            return sutun;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            try
            {
                slkZiyaretci.Properties.DataSource = _ziyaretciServisi.Listele().OrderBy(z => z.Ad).ToList();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        // ===================================================================
        //  İŞLEMLER
        // ===================================================================

        private void BosDurum()
        {
            lblProfil.Text = "Yukarıdan bir ziyaretçi seçin.";
            tabloGecmis.DataSource = null;
            OnerileriTemizle("Bir ziyaretçi seçip \"Yapay zekaya sor\" düğmesine basın. " +
                             "Yapay zeka, ziyaretçinin geçmişine ve profiline göre yaklaşan etkinliklerden en uygun 3 tanesini gerekçesiyle önerir.");
        }

        private void OnerileriTemizle(string yorum)
        {
            tabloOneri.DataSource = null;
            lblYorum.Text = yorum;
            btnBiletKes.Enabled = false;
        }

        private void ZiyaretciSecildi()
        {
            Ziyaretci? z = SeciliZiyaretci;
            btnSor.Enabled = z != null;
            if (z == null)
            {
                BosDurum();
                return;
            }

            try
            {
                List<Bilet> gecmis = _oneriServisi.Gecmis(z);
                lblProfil.Text = $"{z.BilgiOzeti()}\nToplam {gecmis.Count} bilet";     // çok biçimli BilgiOzeti()
                tabloGecmis.DataSource = gecmis;
                OnerileriTemizle("\"Yapay zekaya sor\" düğmesine basın.");
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>
        /// Yapay zekadan öneri alır. async/await: istek birkaç saniye sürer, ekran donmaz.
        /// </summary>
        private async Task OneriAl()
        {
            Ziyaretci? z = SeciliZiyaretci;
            if (z == null)
                return;

            string eskiYazi = btnSor.Text;
            try
            {
                btnSor.Enabled = false;
                slkZiyaretci.Enabled = false;
                btnSor.Text = "Düşünüyor...";
                OnerileriTemizle("Yapay zeka ziyaretçinin geçmişini ve yaklaşan etkinlikleri değerlendiriyor...");
                UseWaitCursor = true;

                OneriSonucu sonuc = await _oneriServisi.OneriAlAsync(z);

                tabloOneri.DataSource = sonuc.Oneriler;
                lblYorum.Text = string.IsNullOrWhiteSpace(sonuc.GenelYorum) ? "" : $"Asistanın notu: {sonuc.GenelYorum}";
                gorunumOneri.FocusedRowHandle = 0;
                btnBiletKes.Enabled = SeciliOneri != null;
            }
            catch (Exception ex)
            {
                OnerileriTemizle("Öneri alınamadı.");
                Mesaj.HataGoster(ex);
            }
            finally
            {
                UseWaitCursor = false;
                btnSor.Text = eskiYazi;
                btnSor.Enabled = SeciliZiyaretci != null;
                slkZiyaretci.Enabled = true;
            }
        }

        /// <summary>Gişe ekranını açar; önerilen etkinlik ve ziyaretçi hazır seçili gelir.</summary>
        private void GiseyeGit()
        {
            if (SeciliOneri is not EtkinlikOnerisi oneri || SeciliZiyaretci is not Ziyaretci z)
                return;

            if (MdiParent is AnaForm anaForm)
                anaForm.FormAc<GiseForm>().Hazirla(oneri.Etkinlik.Id, z.Id);
        }
    }
}
