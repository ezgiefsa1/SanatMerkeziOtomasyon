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
    /// ESERLER (KOLEKSİYON) EKRANI
    ///
    /// Ekran tasarımındaki gibi iki görünüm:
    ///   - Kart görünümü (TileView): her eser görseli, adı, sanatçısı ve durumuyla bir kart
    ///   - Liste görünümü (GridView): klasik tablo, filtre ve arama
    /// İkisi de aynı GridControl'ün iki farklı "görünümü"; veri aynı, sadece gösterim değişiyor.
    /// </summary>
    public class EserListeForm : ListeFormuBase<Eser>
    {
        private readonly EserServisi _servis = new EserServisi();
        private readonly TileView kartlar = new TileView();

        /// <summary>Görseli olmayan eserler için gri yer tutucu resim (bir kez çizilir, tüm kartlarda kullanılır).</summary>
        private static readonly Image GorselYok = YerTutucuCiz();

        public EserListeForm()
        {
            Text = "Eserler";
            Dugme("Kart Görünümü", "Picture", () => tablo.MainView = kartlar);
            Dugme("Liste Görünümü", "Index", () => tablo.MainView = gorunum);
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
            kartlar.OptionsFind.AlwaysVisible = true;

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
            durum.Appearance.Normal.ForeColor = Color.Teal;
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
