using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.UI.Formlar.Kayitlar;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Gise
{
    /// <summary>
    /// GİŞE / BİLET SATIŞ EKRANI
    ///
    ///  ┌───────────────────────────────┬────────────────────┐
    ///  │ Yaklaşan etkinlikler (tablo)  │  BİLET KES paneli  │
    ///  │  - dolu olanlar kırmızı       │  ziyaretçi, tür,   │
    ///  │                               │  adet, toplam      │
    ///  ├───────────────────────────────┴────────────────────┤
    ///  │ Son satışlar (tablo) + Seçili bileti iptal et        │
    ///  └────────────────────────────────────────────────────┘
    ///
    /// Satış kuralları (kontenjan, öğrenci/müzekart uygunluğu, geçmiş etkinlik...) BiletServisi'nde.
    /// Bu form sadece seçimleri toplar, servisi çağırır ve sonucu gösterir.
    /// </summary>
    public class GiseForm : XtraForm
    {
        private readonly EtkinlikServisi _etkinlikServisi = new EtkinlikServisi();
        private readonly ZiyaretciServisi _ziyaretciServisi = new ZiyaretciServisi();
        private readonly BiletServisi _biletServisi = new BiletServisi();

        // Sol: etkinlikler
        private readonly GridControl tabloEtkinlik = new GridControl();
        private readonly GridView gorunumEtkinlik = new GridView();

        // Sağ: bilet kesme paneli
        private readonly LayoutControl panel = new LayoutControl();
        private readonly LabelControl lblEtkinlik = new LabelControl();
        private readonly LabelControl lblEtkinlikAyrinti = new LabelControl();
        private readonly SearchLookUpEdit slkZiyaretci = new SearchLookUpEdit();
        private readonly SimpleButton btnYeniZiyaretci = new SimpleButton();
        private readonly RadioGroup rdgTur = new RadioGroup();
        private readonly SpinEdit spnAdet = new SpinEdit();
        private readonly LabelControl lblToplam = new LabelControl();
        private readonly LabelControl lblFiyatAciklama = new LabelControl();
        private readonly SimpleButton btnBiletKes = new SimpleButton();

        // Alt: son satışlar
        private readonly GridControl tabloSatis = new GridControl();
        private readonly GridView gorunumSatis = new GridView();
        private readonly SimpleButton btnIptal = new SimpleButton();

        public GiseForm()
        {
            Text = "Gişe";
            ArayuzuOlustur();
        }

        private Etkinlik? SeciliEtkinlik => gorunumEtkinlik.GetFocusedRow() as Etkinlik;

        private BiletTuru SeciliTur => rdgTur.EditValue is BiletTuru tur ? tur : BiletTuru.Tam;

        // ===================================================================
        //  ARAYÜZ
        // ===================================================================

        private void ArayuzuOlustur()
        {
            // ---------- Sol: yaklaşan etkinlikler ----------
            Tablo(tabloEtkinlik, gorunumEtkinlik);
            var tarih = gorunumEtkinlik.Columns.AddVisible(nameof(Etkinlik.Tarih), "Tarih");
            tarih.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            tarih.DisplayFormat.FormatString = "dd.MM ddd HH:mm";
            tarih.SortOrder = ColumnSortOrder.Ascending;
            gorunumEtkinlik.Columns.AddVisible(nameof(Etkinlik.Ad), "Etkinlik");
            gorunumEtkinlik.Columns.AddVisible("Merkez.Ad", "Merkez");
            var ucret = gorunumEtkinlik.Columns.AddVisible(nameof(Etkinlik.Ucret), "Ücret");
            ucret.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            ucret.DisplayFormat.FormatString = "c0";
            gorunumEtkinlik.Columns.AddVisible(nameof(Etkinlik.DolulukMetni), "Satılan / Kontenjan");
            var kalan = gorunumEtkinlik.Columns.AddVisible(nameof(Etkinlik.KalanYer), "Kalan");
            gorunumEtkinlik.FormatRules.Add(new GridFormatRule
            {
                Column = kalan,
                ApplyToRow = true,
                Rule = new FormatConditionRuleExpression { Expression = "[KalanYer] <= 0", PredefinedName = "Red Text" }
            });
            gorunumEtkinlik.FocusedRowChanged += (gonderen, e) => PaneliGuncelle();

            // ---------- Sağ: bilet kesme paneli ----------
            // Sağ taraf: üstte kaydırılabilir alanlar (panel), en altta her zaman görünen "Bileti Kes" düğmesi
            var sagTaraf = new PanelControl
            {
                Dock = DockStyle.Right,
                Width = 420,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };
            panel.Dock = DockStyle.Fill;

            lblEtkinlik.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblEtkinlik.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            lblEtkinlik.AutoSizeMode = LabelAutoSizeMode.Vertical;
            lblEtkinlikAyrinti.Appearance.ForeColor = Color.DimGray;
            lblEtkinlikAyrinti.AutoSizeMode = LabelAutoSizeMode.Vertical;

            // Ziyaretçi: yazarak aranabilen açılır liste
            slkZiyaretci.Properties.DisplayMember = "AdSoyad";
            slkZiyaretci.Properties.ValueMember = "Id";
            slkZiyaretci.Properties.NullText = "Ziyaretçi arayın / seçin";
            slkZiyaretci.Properties.View.OptionsBehavior.AutoPopulateColumns = false;
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.AdSoyad), "Ad Soyad");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.Telefon), "Telefon");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.OgrenciMi), "Öğrenci");
            slkZiyaretci.Properties.View.Columns.AddVisible(nameof(Ziyaretci.MuzeKartVarMi), "Müzekart");
            slkZiyaretci.EditValueChanged += (gonderen, e) => ZiyaretciSecildi();

            btnYeniZiyaretci.Text = "Yeni ziyaretçi kaydı...";
            btnYeniZiyaretci.Click += (gonderen, e) => YeniZiyaretci();

            rdgTur.Properties.Items.Add(new RadioGroupItem(BiletTuru.Tam, "Tam"));
            rdgTur.Properties.Items.Add(new RadioGroupItem(BiletTuru.Ogrenci, "Öğrenci"));
            rdgTur.Properties.Items.Add(new RadioGroupItem(BiletTuru.MuzeKart, "Müzekart"));
            rdgTur.Properties.Columns = 3;
            rdgTur.EditValue = BiletTuru.Tam;
            rdgTur.EditValueChanged += (gonderen, e) => ToplamiGuncelle();

            spnAdet.Properties.IsFloatValue = false;
            spnAdet.Properties.MinValue = 1;
            spnAdet.Properties.MaxValue = BiletServisi.TekSeferdeEnFazla;
            spnAdet.Value = 1;
            spnAdet.EditValueChanged += (gonderen, e) => ToplamiGuncelle();

            lblToplam.Appearance.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            lblFiyatAciklama.Appearance.ForeColor = Color.DimGray;
            lblFiyatAciklama.AutoSizeMode = LabelAutoSizeMode.Vertical;

            btnBiletKes.Text = "Bileti Kes";
            btnBiletKes.Appearance.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnBiletKes.Dock = DockStyle.Bottom;
            btnBiletKes.Height = 52;
            btnBiletKes.Click += (gonderen, e) => BiletKes();

            panel.BeginUpdate();
            PanelOgesi("", lblEtkinlik);
            PanelOgesi("", lblEtkinlikAyrinti);
            PanelOgesi("Ziyaretçi", slkZiyaretci);
            PanelOgesi("", btnYeniZiyaretci);
            PanelOgesi("Bilet türü", rdgTur, 66);         // yükseklik, üstteki etiketi de kapsıyor
            PanelOgesi("Adet", spnAdet);
            PanelOgesi("Toplam", lblToplam, 64);
            PanelOgesi("", lblFiyatAciklama);
            panel.Root.AddItem(new EmptySpaceItem());     // altta boşluk, öğeler yukarıda toplansın
            panel.EndUpdate();

            sagTaraf.Controls.Add(panel);
            sagTaraf.Controls.Add(btnBiletKes);

            // ---------- Alt: son satışlar ----------
            var altPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 200 };
            var lblSatis = new LabelControl { Text = "Son satışlar", Dock = DockStyle.Top, Padding = new Padding(8, 6, 0, 6) };
            lblSatis.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            Tablo(tabloSatis, gorunumSatis);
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
            fiyat.DisplayFormat.FormatString = "c0";
            gorunumSatis.Columns.AddVisible(nameof(Bilet.SatanPersonel), "Satan");

            btnIptal.Text = "Seçili bileti iptal et";
            btnIptal.Dock = DockStyle.Bottom;
            btnIptal.Height = 34;
            btnIptal.Click += (gonderen, e) => BiletIptal();

            altPanel.Controls.Add(tabloSatis);
            altPanel.Controls.Add(btnIptal);
            altPanel.Controls.Add(lblSatis);

            // Yerleşim sırası önemli: önce dolgu (Fill), sonra sağ, sonra alt.
            Controls.Add(tabloEtkinlik);
            Controls.Add(sagTaraf);
            Controls.Add(altPanel);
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
            gorunum.OptionsDetail.EnableMasterViewMode = false;     // "+" ile açılan alt tablolar olmasın
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        }

        private void PanelOgesi(string etiket, Control kontrol, int yukseklik = 0)
        {
            LayoutControlItem oge = panel.Root.AddItem(etiket, kontrol);
            oge.TextVisible = etiket.Length > 0;
            oge.TextLocation = DevExpress.Utils.Locations.Top;     // etiket kutunun üstünde
            if (yukseklik > 0)
            {
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(100, yukseklik);
                oge.MaxSize = new Size(0, yukseklik);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Yenile();
        }

        // ===================================================================
        //  VERİ
        // ===================================================================

        private void Yenile()
        {
            try
            {
                int? seciliId = SeciliEtkinlik?.Id;

                // Biletleriyle birlikte (doluluk için), sadece henüz başlamamış etkinlikler
                tabloEtkinlik.DataSource = _etkinlikServisi.Listele()
                    .Where(e => e.Tarih >= DateTime.Now)
                    .OrderBy(e => e.Tarih)
                    .ToList();
                gorunumEtkinlik.BestFitColumns();

                // Yenilemeden önce seçili olan etkinlik yeniden seçili gelsin
                if (seciliId.HasValue)
                    EtkinligiSec(seciliId.Value);

                ZiyaretcileriYukle();

                tabloSatis.DataSource = _biletServisi.SonSatislar(50);
                gorunumSatis.BestFitColumns();

                PaneliGuncelle();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>Tabloda verilen Id'ye sahip etkinliğin satırını seçer.</summary>
        private void EtkinligiSec(int etkinlikId)
        {
            for (int satir = 0; satir < gorunumEtkinlik.RowCount; satir++)
            {
                if (gorunumEtkinlik.GetRow(satir) is Etkinlik e && e.Id == etkinlikId)
                {
                    gorunumEtkinlik.FocusedRowHandle = satir;
                    return;
                }
            }
        }

        /// <summary>
        /// Başka bir ekrandan (AI Asistan) gelindiğinde etkinliği ve ziyaretçiyi hazır seçer.
        /// Görevliye sadece adedi kontrol edip "Bileti Kes"e basmak kalır.
        /// </summary>
        public void Hazirla(int etkinlikId, int ziyaretciId)
        {
            Yenile();
            EtkinligiSec(etkinlikId);
            slkZiyaretci.EditValue = ziyaretciId;     // tür de ZiyaretciSecildi() ile otomatik seçilir
        }

        private void ZiyaretcileriYukle()
        {
            slkZiyaretci.Properties.DataSource = _ziyaretciServisi.Listele().OrderBy(z => z.Ad).ToList();
        }

        /// <summary>Seçili etkinliğin bilgilerini panele yazar.</summary>
        private void PaneliGuncelle()
        {
            Etkinlik? etkinlik = SeciliEtkinlik;
            if (etkinlik == null)
            {
                lblEtkinlik.Text = "Soldan bir etkinlik seçin";
                lblEtkinlikAyrinti.Text = "";
                btnBiletKes.Enabled = false;
            }
            else
            {
                lblEtkinlik.Text = etkinlik.Ad;
                lblEtkinlikAyrinti.Text =
                    $"{etkinlik.Tarih:dd MMMM yyyy dddd, HH:mm} · {etkinlik.Merkez?.Ad}\n" +
                    $"{etkinlik.TurMetni} · Kalan yer: {etkinlik.KalanYer} / {etkinlik.Kontenjan}";
                btnBiletKes.Enabled = true;     // dolu olsa da basılabilir: kontenjan kontrolü serviste
            }
            ToplamiGuncelle();
        }

        /// <summary>
        /// Toplam tutarı anında hesaplar.
        /// ÇOK BİÇİMLİLİK: Fabrika seçilen türe göre TamBilet / OgrenciBilet / MuzeKartBilet üretir;
        /// FiyatHesapla() o sınıfın kuralıyla çalışır. Burada if/else ile fiyat hesaplamıyoruz.
        /// </summary>
        private void ToplamiGuncelle()
        {
            Etkinlik? etkinlik = SeciliEtkinlik;
            if (etkinlik == null)
            {
                lblToplam.Text = "-";
                lblFiyatAciklama.Text = "";
                return;
            }

            Bilet ornek = BiletFabrikasi.Olustur(SeciliTur);
            decimal birim = ornek.FiyatHesapla(etkinlik.Ucret);
            ornek.Fiyat = birim;
            int adet = (int)spnAdet.Value;

            lblToplam.Text = $"{birim * adet:N2} ₺";
            lblFiyatAciklama.Text = $"{adet} × {ornek.BiletAciklamasi().Replace(" - ", ": ")}\n" +
                                    $"({ornek.GetType().Name}.FiyatHesapla() ile hesaplandı)";
        }

        /// <summary>Ziyaretçi seçilince ona uygun bilet türü otomatik önerilir.</summary>
        private void ZiyaretciSecildi()
        {
            if (slkZiyaretci.GetSelectedDataRow() is not Ziyaretci z)
                return;

            rdgTur.EditValue = z.OgrenciMi ? BiletTuru.Ogrenci
                             : z.MuzeKartVarMi ? BiletTuru.MuzeKart
                             : BiletTuru.Tam;
        }

        // ===================================================================
        //  İŞLEMLER
        // ===================================================================

        private void BiletKes()
        {
            Etkinlik? etkinlik = SeciliEtkinlik;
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
                List<Bilet> biletler = _biletServisi.BiletSat(etkinlik.Id, ziyaretciId, SeciliTur, adet);

                decimal toplam = biletler.Sum(b => b.Fiyat);
                Mesaj.Bilgi($"{biletler.Count} adet {biletler[0].TurAdi.ToLower()} bilet kesildi.\n" +
                            $"Etkinlik: {etkinlik.Ad}\nToplam: {toplam:N2} ₺", "Satış Tamamlandı");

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
                Mesaj.Uyari("İptal etmek için alttaki listeden bir bilet seçin.");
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
