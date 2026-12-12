using System.Globalization;
using System.IO;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Views.Tile;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Business.YapayZeka;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.UI.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Kayitlar
{
    /// <summary>
    /// ESERLER (KOLEKSİYON) EKRANI — tasarım taslağındaki "Koleksiyon"
    ///
    /// Üstte başlık ve FİLTRELER: Ara, Merkez, Teknik, Dönem.
    /// Altta iki görünüm:
    ///   - Kart görünümü (TileView): her eser görseli, adı, sanatçısı ve durumuyla bir kart
    ///   - Liste görünümü (GridView): klasik tablo
    /// İkisi de aynı GridControl'ün iki farklı "görünümü"; veri aynı, sadece gösterim değişiyor.
    ///
    /// FİLTRELEME: Eserler bir kez veritabanından alınır (_tumEserler). Filtre değişince
    /// veritabanına tekrar gidilmez; bellekteki liste LINQ ile süzülür (Where) ve tabloya verilir.
    /// </summary>
    public class EserListeForm : ListeFormuBase<Eser>
    {
        private const string Tumu = "Tümü";
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly EserServisi _servis = new EserServisi();
        private readonly TileView kartlar = new TileView();

        // Veritabanından gelen tüm eserler (filtreler bu listeyi süzer)
        private List<Eser> _tumEserler = new();

        // Başlık ve filtreler
        private readonly Label lblAltBaslik = new Label();
        private readonly TextEdit txtAra = new TextEdit();
        private readonly ComboBoxEdit cmbMerkez = new ComboBoxEdit();
        private readonly ComboBoxEdit cmbTeknik = new ComboBoxEdit();
        private readonly ComboBoxEdit cmbDonem = new ComboBoxEdit();

        /// <summary>Görseli olmayan eserler için gri yer tutucu resim (bir kez çizilir, tüm kartlarda kullanılır).</summary>
        private static readonly Image GorselYok = YerTutucuCiz();

        public EserListeForm()
        {
            Text = "Eserler";
            Dugme("Kart Görünümü", "Picture", () => tablo.MainView = kartlar);
            Dugme("Liste Görünümü", "Index", () => tablo.MainView = gorunum);

            Controls.Add(FiltrePaneli());

            // Yerleşim sırası (sondan eklenen önce yerleşir): düğmeler en üstte, altında filtreler, kalan alan tablo
            Controls.SetChildIndex(tablo, 0);
            Controls.SetChildIndex(dugmePaneli, Controls.Count - 1);
        }

        // ===================================================================
        //  FİLTRELER
        // ===================================================================

        private Control FiltrePaneli()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 132, Padding = new Padding(16, 8, 16, 12), BackColor = Tema.Zemin };

            var lblBaslik = new Label { Text = "Koleksiyon", AutoSize = true, Location = new Point(14, 6), Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Tema.Metin };
            lblAltBaslik.AutoSize = true;
            lblAltBaslik.Location = new Point(17, 40);
            lblAltBaslik.Font = new Font("Segoe UI", 10F);
            lblAltBaslik.ForeColor = Tema.IkincilMetin;

            // Beyaz filtre kutusu: üst satırda etiketler, alt satırda kutular
            var kutu = new TableLayoutPanel
            {
                Location = new Point(16, 66),
                Height = 56,
                ColumnCount = 5,
                RowCount = 2,
                BackColor = Tema.Kart,
                Padding = new Padding(10, 4, 10, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22));
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));

            txtAra.Properties.NullValuePrompt = "Eser, sanatçı ya da teknik ara...";
            txtAra.EditValueChanged += (gonderen, e) => FiltreyiUygula();

            int sutun = 0;
            foreach (var (etiket, kontrol) in new (string, Control)[] { ("Ara", txtAra), ("Merkez", cmbMerkez), ("Teknik", cmbTeknik), ("Dönem", cmbDonem) })
            {
                kutu.Controls.Add(new Label { Text = etiket, AutoSize = true, ForeColor = Tema.IkincilMetin, Font = new Font("Segoe UI", 8.5F) }, sutun, 0);
                kontrol.Dock = DockStyle.Fill;
                kontrol.Margin = new Padding(0, 0, 10, 0);
                kutu.Controls.Add(kontrol, sutun, 1);
                sutun++;
            }

            foreach (ComboBoxEdit cmb in new[] { cmbMerkez, cmbTeknik, cmbDonem })
            {
                cmb.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;   // sadece listeden seçilsin
                cmb.SelectedIndexChanged += (gonderen, e) => FiltreyiUygula();
            }

            var btnTemizle = new SimpleButton { Text = "Temizle", Dock = DockStyle.Fill };
            btnTemizle.Click += (gonderen, e) => FiltreleriTemizle();
            kutu.Controls.Add(btnTemizle, 4, 1);

            // Filtre kutusu panelin genişliğini izlesin
            panel.Resize += (gonderen, e) => kutu.Width = panel.Width - 32;
            panel.Controls.AddRange(new Control[] { lblBaslik, lblAltBaslik, kutu });
            return panel;
        }

        /// <summary>
        /// Veritabanından eserleri sergi ve merkez bilgisiyle alır, filtre seçeneklerini doldurur
        /// ve filtrelenmiş listeyi döndürür. ListeFormuBase'in VeriGetir() metodunu eziyor (override).
        /// "Yenile", kayıt ekleme / düzenleme / silme sonrası da bu çalışır.
        /// </summary>
        protected override IEnumerable<Eser> VeriGetir()
        {
            _tumEserler = _servis.KoleksiyonListesi();
            FiltreSecenekleriniDoldur();
            return Filtrele();
        }

        /// <summary>Açılır listeleri eldeki eserlerden doldurur ("Tümü" + benzersiz değerler, alfabetik).</summary>
        private void FiltreSecenekleriniDoldur()
        {
            Doldur(cmbMerkez, _tumEserler.SelectMany(e => e.Sergiler).Where(s => s.Merkez != null).Select(s => s.Merkez.Ad));
            Doldur(cmbTeknik, _tumEserler.Select(e => e.Teknik));
            Doldur(cmbDonem, _tumEserler.OrderBy(e => e.Yil ?? int.MaxValue).Select(e => e.Donem), siralama: false);
        }

        private void Doldur(ComboBoxEdit cmb, IEnumerable<string?> degerler, bool siralama = true)
        {
            string? secili = cmb.SelectedItem as string;
            var liste = degerler.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d!).Distinct();
            if (siralama)
                liste = liste.OrderBy(d => d, StringComparer.Create(Tr, true));

            cmb.Properties.Items.BeginUpdate();
            cmb.Properties.Items.Clear();
            cmb.Properties.Items.Add(Tumu);
            cmb.Properties.Items.AddRange(liste.ToArray());
            cmb.Properties.Items.EndUpdate();

            // Önceki seçim hâlâ varsa koru, yoksa "Tümü"
            cmb.SelectedItem = secili != null && cmb.Properties.Items.Contains(secili) ? secili : Tumu;
        }

        /// <summary>LINQ ile bellekte süzme: her dolu filtre bir Where koşulu ekler.</summary>
        private List<Eser> Filtrele()
        {
            IEnumerable<Eser> sonuc = _tumEserler;

            string ara = txtAra.Text.Trim();
            if (ara.Length > 0)
                sonuc = sonuc.Where(e => Icerir(e.Ad, ara) || Icerir(e.Sanatci?.AdSoyad, ara) || Icerir(e.Teknik, ara));

            if (Secim(cmbMerkez) is string merkez)
                sonuc = sonuc.Where(e => e.Sergiler.Any(s => s.Merkez?.Ad == merkez));

            if (Secim(cmbTeknik) is string teknik)
                sonuc = sonuc.Where(e => e.Teknik == teknik);

            if (Secim(cmbDonem) is string donem)
                sonuc = sonuc.Where(e => e.Donem == donem);

            List<Eser> liste = sonuc.ToList();
            AltBasligiGuncelle(liste.Count);
            return liste;
        }

        /// <summary>Türkçe büyük/küçük harf duyarsız arama ("ışık" yazınca "Işık" da bulunsun).</summary>
        private static bool Icerir(string? metin, string aranan)
            => metin != null && Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;

        /// <summary>"Tümü" seçiliyse null, değilse seçilen değer.</summary>
        private static string? Secim(ComboBoxEdit cmb)
            => cmb.SelectedItem is string s && s != Tumu ? s : null;

        private void FiltreyiUygula()
        {
            if (!IsHandleCreated)
                return;      // form açılırken kutular doldurulurken tetiklenmesin
            tablo.DataSource = Filtrele();
        }

        private void FiltreleriTemizle()
        {
            txtAra.Text = "";
            cmbMerkez.SelectedItem = Tumu;
            cmbTeknik.SelectedItem = Tumu;
            cmbDonem.SelectedItem = Tumu;
            FiltreyiUygula();
        }

        private void AltBasligiGuncelle(int gosterilen)
        {
            int sanatciSayisi = _tumEserler.Select(e => e.SanatciId).Distinct().Count();
            lblAltBaslik.Text = gosterilen == _tumEserler.Count
                ? $"{_tumEserler.Count} eser · {sanatciSayisi} sanatçı"
                : $"{_tumEserler.Count} eserden {gosterilen} tanesi gösteriliyor · {sanatciSayisi} sanatçı";
        }

        protected override BaseServis<Eser> Servis => _servis;

        protected override void SutunlariOlustur()
        {
            // ---- Liste görünümü ----
            gorunum.Columns.AddVisible(nameof(Eser.EnvanterNo), "Envanter No");
            gorunum.Columns.AddVisible(nameof(Eser.Ad), "Eser Adı");
            gorunum.Columns.AddVisible("Sanatci.AdSoyad", "Sanatçı");      // ilişkili tablodan alan
            gorunum.Columns.AddVisible(nameof(Eser.Yil), "Yıl");
            gorunum.Columns.AddVisible(nameof(Eser.Teknik), "Teknik");
            gorunum.Columns.AddVisible(nameof(Eser.DurumMetni), "Durum");

            // ---- Kart görünümü ----
            KartlariHazirla();
            tablo.MainView = kartlar;     // açılışta kartlar
        }

        private void KartlariHazirla()
        {
            tablo.ViewCollection.Add(kartlar);
            kartlar.GridControl = tablo;
            kartlar.OptionsBehavior.AutoPopulateColumns = false;
            kartlar.OptionsTiles.ItemSize = new Size(230, 262);
            kartlar.OptionsTiles.Orientation = Orientation.Vertical;     // kartlar satır satır dizilsin
            kartlar.OptionsFind.AlwaysVisible = false;                   // arama artık üstteki filtre kutusunda
            kartlar.Appearance.ItemFocused.BorderColor = Tema.Vurgu;     // seçili kartın çerçevesi yeşil (taslaktaki gibi)
            gorunum.OptionsFind.AlwaysVisible = false;

            var sutunGorsel = kartlar.Columns.AddVisible(nameof(Eser.Gorsel));
            var sutunAd = kartlar.Columns.AddVisible(nameof(Eser.Ad));
            var sutunSanatci = kartlar.Columns.AddVisible("Sanatci.AdSoyad");
            var sutunYil = kartlar.Columns.AddVisible(nameof(Eser.Yil));
            var sutunDurum = kartlar.Columns.AddVisible(nameof(Eser.DurumMetni));

            // Kartın şablonu: hangi alan kartın neresinde görünecek
            var gorsel = new TileViewItemElement { Column = sutunGorsel };
            gorsel.ImageOptions.ImageAlignment = TileItemContentAlignment.TopCenter;
            gorsel.ImageOptions.ImageScaleMode = TileItemImageScaleMode.ZoomInside;
            gorsel.ImageOptions.ImageSize = new Size(206, 150);

            var ad = new TileViewItemElement
            {
                Column = sutunAd,
                TextAlignment = TileItemContentAlignment.Manual,
                TextLocation = new Point(0, 158),
                Width = 206                                   // kart genişliğini aşmasın
            };
            ad.Appearance.Normal.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            TekSatir(ad);

            var sanatci = new TileViewItemElement
            {
                Column = sutunSanatci,
                TextAlignment = TileItemContentAlignment.Manual,
                TextLocation = new Point(0, 184),
                Width = 206
            };
            TekSatir(sanatci);

            var yil = new TileViewItemElement
            {
                Column = sutunYil,
                TextAlignment = TileItemContentAlignment.Manual,
                TextLocation = new Point(0, 206)
            };

            var durum = new TileViewItemElement
            {
                Column = sutunDurum,
                TextAlignment = TileItemContentAlignment.Manual,
                TextLocation = new Point(0, 226),             // kendi satırında, "Restorasyonda" sığsın
                Width = 206
            };
            durum.Appearance.Normal.ForeColor = Tema.Vurgu;
            TekSatir(durum);

            foreach (var oge in new[] { gorsel, ad, sanatci, yil, durum })
                kartlar.TileTemplate.Add(oge);

            // Görseli olmayan karta yer tutucu koy
            kartlar.ItemCustomize += (gonderen, e) =>
            {
                if (kartlar.GetRow(e.RowHandle) is Eser eser && eser.Gorsel == null)
                    e.Item.Elements[0].ImageOptions.Image = GorselYok;
            };

            kartlar.ItemDoubleClick += (gonderen, e) => Duzenle();
        }

        /// <summary>Metin tek satırda kalsın, sığmazsa sonu "..." ile kesilsin (alt satıra taşıp üst üste binmesin).</summary>
        private static void TekSatir(TileViewItemElement oge)
        {
            oge.Appearance.Normal.TextOptions.WordWrap = DevExpress.Utils.WordWrap.NoWrap;
            oge.Appearance.Normal.TextOptions.Trimming = DevExpress.Utils.Trimming.EllipsisCharacter;
        }

        protected override Eser YeniKayit() => new Eser();

        protected override XtraForm DuzenlemeFormu(Eser kayit) => new EserDuzenleForm(kayit, _servis);

        private static Image YerTutucuCiz()
        {
            var resim = new Bitmap(206, 150);
            using Graphics g = Graphics.FromImage(resim);
            g.Clear(Color.FromArgb(226, 223, 216));
            using var yazi = new Font("Segoe UI", 10F);
            TextRenderer.DrawText(g, "Görsel yok", yazi, new Rectangle(0, 0, 206, 150), Color.DimGray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return resim;
        }
    }

    /// <summary>
    /// ESER EKLEME / DÜZENLEME PENCERESİ
    ///
    /// LookUpEdit: Sanatçı seçimi. Ekranda sanatçının adı görünür, nesneye Id'si yazılır
    ///             (DisplayMember = "AdSoyad", ValueMember = "Id"). Yabancı anahtarın arayüzdeki karşılığı.
    /// ImageComboBoxEdit: Durum seçimi (enum değerleri).
    /// PictureEdit: Görsel. Resim, byte[] olarak saklanıyor (PictureStoreMode.ByteArray).
    /// </summary>
    public class EserDuzenleForm : DuzenlemeFormuBase<Eser>
    {
        private readonly TextEdit txtAd = new TextEdit();
        private readonly LookUpEdit lkpSanatci = new LookUpEdit();
        private readonly SpinEdit spnYil = YilKutusu();
        private readonly TextEdit txtTeknik = new TextEdit();
        private readonly TextEdit txtBoyut = new TextEdit();
        private readonly TextEdit txtEnvanterNo = new TextEdit();
        private readonly ImageComboBoxEdit cmbDurum = new ImageComboBoxEdit();
        private readonly PictureEdit picGorsel = new PictureEdit();
        private readonly SimpleButton btnGorselSec = new SimpleButton();
        private readonly SimpleButton btnGorselKaldir = new SimpleButton();
        private readonly MemoEdit txtAciklama = new MemoEdit();
        private readonly SimpleButton btnYapayZeka = new SimpleButton();
        private readonly SergiMetniServisi _sergiMetni = new SergiMetniServisi();

        public EserDuzenleForm(Eser kayit, EserServisi servis)
            : base(kayit, servis, "Eser", new Size(600, 720))
        {
        }

        protected override void AlanlariOlustur()
        {
            // Sanatçı listesi
            lkpSanatci.Properties.DataSource = new SanatciServisi().Listele().OrderBy(s => s.Soyad).ToList();
            lkpSanatci.Properties.DisplayMember = "AdSoyad";
            lkpSanatci.Properties.ValueMember = "Id";
            lkpSanatci.Properties.Columns.Add(new LookUpColumnInfo("AdSoyad", "Sanatçı"));
            lkpSanatci.Properties.Columns.Add(new LookUpColumnInfo("Uyruk", "Uyruk"));
            lkpSanatci.Properties.NullText = "Sanatçı seçin";

            // Durum seçenekleri (enum)
            cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Depoda", EserDurumu.Depoda));
            cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Sergide", EserDurumu.Sergide));
            cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Restorasyonda", EserDurumu.Restorasyonda));
            cmbDurum.Properties.Items.Add(new ImageComboBoxItem("Ödünç verildi", EserDurumu.OduncVerildi));

            // Görsel
            picGorsel.Properties.SizeMode = PictureSizeMode.Zoom;
            picGorsel.Properties.PictureStoreMode = PictureStoreMode.ByteArray;
            btnGorselSec.Text = "Görsel seç...";
            btnGorselSec.Click += (gonderen, e) => GorselSec();
            btnGorselKaldir.Text = "Görseli kaldır";
            btnGorselKaldir.Click += (gonderen, e) => picGorsel.EditValue = null;

            Alan("Eser adı", txtAd);
            Alan("Sanatçı", lkpSanatci);
            Alan("Yıl", spnYil);
            Alan("Teknik", txtTeknik);
            Alan("Boyut", txtBoyut);
            Alan("Envanter no", txtEnvanterNo);
            Alan("Durum", cmbDurum);
            Alan("Görsel", picGorsel, 140);
            Alan(" ", btnGorselSec);
            Alan(" ", btnGorselKaldir);
            btnYapayZeka.Text = "Yapay zeka ile sergi metni üret";
            btnYapayZeka.ImageOptions.SvgImage = DevExpress.Images.ImageResourceCache.Default
                .GetSvgImage("svgimages/icon%20builder/business_idea.svg");
            btnYapayZeka.ImageOptions.SvgImageSize = new Size(16, 16);
            btnYapayZeka.Click += async (gonderen, e) => await SergiMetniUret();

            Alan("Açıklama", txtAciklama, 120);
            Alan(" ", btnYapayZeka);
            txtAciklama.Properties.NullValuePrompt = "Sergi metni: kendiniz yazabilir ya da yapay zekaya ürettirebilirsiniz";
        }

        /// <summary>
        /// YAPAY ZEKA ÖZELLİĞİ
        /// Formdaki güncel bilgilerle (henüz kaydedilmemiş olsa da) sergi metni üretir.
        /// "async void" yerine "async Task" + olay içinde await: hata olursa try/catch yakalayabilsin diye.
        /// İstek sürerken düğme kapalı ve yazısı "Üretiliyor..." olur; pencere donmaz.
        /// </summary>
        private async Task SergiMetniUret()
        {
            if (!string.IsNullOrWhiteSpace(txtAciklama.Text) &&
                !Mesaj.Onay("Açıklama alanındaki mevcut metin, yapay zekanın üreteceği metinle değiştirilecek. Devam edilsin mi?"))
                return;

            // Formdaki değerleri geçici bir nesneye al (asıl kayıt Kaydet'e basılınca değişir)
            var taslak = new Eser
            {
                Ad = txtAd.Text.Trim(),
                Yil = BosOlabilenSayi(spnYil),
                Teknik = txtTeknik.Text.Trim(),
                Boyut = txtBoyut.Text.Trim()
            };
            var sanatci = lkpSanatci.GetSelectedDataRow() as Sanatci;

            string eskiYazi = btnYapayZeka.Text;
            try
            {
                btnYapayZeka.Enabled = false;
                btnYapayZeka.Text = "Üretiliyor...";
                UseWaitCursor = true;

                string metin = await _sergiMetni.UretAsync(taslak, sanatci);
                txtAciklama.Text = metin;
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);     // YapayZekaException -> anlaşılır uyarı (anahtar yok, kota doldu...)
            }
            finally
            {
                UseWaitCursor = false;
                btnYapayZeka.Text = eskiYazi;
                btnYapayZeka.Enabled = true;
            }
        }

        private void GorselSec()
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "Resim dosyaları (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Eser görseli seçin"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                picGorsel.EditValue = File.ReadAllBytes(dialog.FileName);
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        protected override void FormaYaz(Eser kayit)
        {
            txtAd.Text = kayit.Ad;
            lkpSanatci.EditValue = kayit.SanatciId == 0 ? null : kayit.SanatciId;
            spnYil.EditValue = kayit.Yil;
            txtTeknik.Text = kayit.Teknik;
            txtBoyut.Text = kayit.Boyut;
            txtEnvanterNo.Text = kayit.EnvanterNo;
            cmbDurum.EditValue = kayit.Durum;
            picGorsel.EditValue = kayit.Gorsel;
            txtAciklama.Text = kayit.Aciklama;
        }

        protected override void FormdanOku(Eser kayit)
        {
            kayit.Ad = txtAd.Text.Trim();
            kayit.SanatciId = lkpSanatci.EditValue is int sanatciId ? sanatciId : 0;   // seçilmediyse 0 -> servis "Sanatçı seçilmelidir" der
            kayit.Yil = BosOlabilenSayi(spnYil);
            kayit.Teknik = txtTeknik.Text.Trim();
            kayit.Boyut = txtBoyut.Text.Trim();
            kayit.EnvanterNo = txtEnvanterNo.Text.Trim();
            kayit.Durum = cmbDurum.EditValue is EserDurumu durum ? durum : EserDurumu.Depoda;
            kayit.Gorsel = picGorsel.EditValue as byte[];
            kayit.Aciklama = txtAciklama.Text.Trim();
        }
    }
}
