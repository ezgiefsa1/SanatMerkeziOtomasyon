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

        // Sağdaki detay paneli
        private readonly Panel detayPaneli = new Panel();
        private readonly PictureEdit picDetay = new PictureEdit();
        private readonly Label lblDetayAd = new Label();
        private readonly Label lblDetaySanatci = new Label();
        private readonly Label lblDetayBilgi = new Label();
        private readonly Label lblDetaySergi = new Label();
        private readonly MemoEdit memMetin = new MemoEdit();
        private readonly Label lblKaydedilmedi = new Label();
        private readonly SimpleButton btnUret = new SimpleButton();
        private readonly SimpleButton btnAciklamayaKaydet = new SimpleButton();
        private readonly SimpleButton btnDetayDuzenle = new SimpleButton();
        private readonly SergiMetniServisi _sergiMetni = new SergiMetniServisi();
        private Eser? _detayEseri;

        /// <summary>Görseli olmayan eserler için gri yer tutucu resim (bir kez çizilir, tüm kartlarda kullanılır).</summary>
        private static readonly Image GorselYok = YerTutucuCiz();

        public EserListeForm()
        {
            Text = "Eserler";
            Dugme("Kart Görünümü", "Picture", () => tablo.MainView = kartlar);
            Dugme("Liste Görünümü", "ListBullets", () => tablo.MainView = gorunum);

            baslikPaneli.Visible = false;     // bu ekranın kendi başlığı var ("Koleksiyon" + filtreler)
            Controls.Add(FiltrePaneli());
            Controls.Add(DetayPaneli());

            // Yerleşim sırası (sondan eklenen önce yerleşir): düğmeler en üstte, altında filtreler,
            // sağda detay paneli, kalan alan kartlar / tablo
            Controls.SetChildIndex(tablo, 0);
            Controls.SetChildIndex(detayPaneli, 1);
            Controls.SetChildIndex(dugmePaneli, Controls.Count - 1);

            // Seçili eser değişince (kart ya da liste görünümünde) detay paneli güncellensin
            kartlar.FocusedRowChanged += (gonderen, e) => DetayGoster();
            gorunum.FocusedRowChanged += (gonderen, e) => DetayGoster();
            tablo.DataSourceChanged += (gonderen, e) =>
            {
                if (IsHandleCreated)
                    BeginInvoke(new Action(DetayGoster));     // tablo yeni veriyi yerleştirdikten sonra çalışsın
            };
        }

        // ===================================================================
        //  DETAY PANELİ (taslaktaki "Eser Detayı")
        // ===================================================================

        private Control DetayPaneli()
        {
            detayPaneli.Dock = DockStyle.Right;
            detayPaneli.Width = 400;
            detayPaneli.BackColor = Tema.Zemin;
            detayPaneli.Padding = new Padding(0, 0, 16, 16);

            // Beyaz, çerçeveli kutu; içerik sığmazsa kaydırma çubuğu çıksın
            var kutu = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart, AutoScroll = true, Padding = new Padding(18, 14, 18, 14) };
            kutu.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Tema.Cerceve);
                e.Graphics.DrawRectangle(kalem, 0, 0, kutu.Width - 1, kutu.Height - 1);
            };

            var yigin = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, BackColor = Tema.Kart };
            yigin.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            const int icGenislik = 340;

            yigin.Controls.Add(new Label { Text = "Eser Detayı", AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Tema.Metin, Margin = new Padding(0, 0, 0, 10) });

            picDetay.Properties.ReadOnly = true;
            picDetay.Properties.ShowMenu = false;
            picDetay.Properties.SizeMode = PictureSizeMode.Zoom;
            picDetay.Properties.NullText = "Görsel yok";
            picDetay.Properties.Appearance.BackColor = Tema.ZeminKoyu;
            picDetay.Size = new Size(icGenislik, 170);
            picDetay.Margin = new Padding(0, 0, 0, 12);
            yigin.Controls.Add(picDetay);

            lblDetayAd.AutoSize = true;
            lblDetayAd.MaximumSize = new Size(icGenislik, 0);
            lblDetayAd.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblDetayAd.ForeColor = Tema.Metin;
            yigin.Controls.Add(lblDetayAd);

            lblDetaySanatci.AutoSize = true;
            lblDetaySanatci.MaximumSize = new Size(icGenislik, 0);
            lblDetaySanatci.Font = new Font("Segoe UI", 10F);
            lblDetaySanatci.ForeColor = Tema.IkincilMetin;
            lblDetaySanatci.Margin = new Padding(3, 2, 3, 10);
            yigin.Controls.Add(lblDetaySanatci);

            lblDetayBilgi.AutoSize = true;
            lblDetayBilgi.MaximumSize = new Size(icGenislik, 0);
            lblDetayBilgi.Font = new Font("Segoe UI", 9.5F);
            lblDetayBilgi.ForeColor = Tema.Metin;
            yigin.Controls.Add(lblDetayBilgi);

            lblDetaySergi.AutoSize = true;
            lblDetaySergi.MaximumSize = new Size(icGenislik, 0);
            lblDetaySergi.Font = new Font("Segoe UI", 9.5F);
            lblDetaySergi.ForeColor = Tema.Vurgu;
            lblDetaySergi.Margin = new Padding(3, 6, 3, 12);
            yigin.Controls.Add(lblDetaySergi);

            yigin.Controls.Add(YapayZekaKutusu(icGenislik));

            btnDetayDuzenle.Text = "Tüm alanları düzenle...";
            btnDetayDuzenle.ImageOptions.ImageUri.Uri = "Edit;Size16x16";
            btnDetayDuzenle.Size = new Size(icGenislik, 34);
            btnDetayDuzenle.Margin = new Padding(0, 12, 0, 0);
            btnDetayDuzenle.Click += (gonderen, e) => Duzenle();
            yigin.Controls.Add(btnDetayDuzenle);

            kutu.Controls.Add(yigin);
            detayPaneli.Controls.Add(kutu);
            return detayPaneli;
        }

        /// <summary>
        /// Taslaktaki yeşil çerçeveli kutu: yapay zekanın ürettiği sergi metni,
        /// "Yeniden Üret" ve "Açıklamaya Kaydet" düğmeleri.
        /// </summary>
        private Control YapayZekaKutusu(int genislik)
        {
            var kutu = new TableLayoutPanel
            {
                AutoSize = true,
                ColumnCount = 2,
                Width = genislik,
                BackColor = Color.FromArgb(0xF2, 0xF8, 0xF7),
                Padding = new Padding(12, 10, 12, 12),
                Margin = new Padding(0)
            };
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            kutu.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            kutu.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Color.FromArgb(0xCF, 0xE0, 0xDE));
                e.Graphics.DrawRectangle(kalem, 0, 0, kutu.Width - 1, kutu.Height - 1);
            };

            var baslik = new Label { Text = "Yapay zeka ile sergi metni", AutoSize = true, Font = new Font("Segoe UI", 10F, FontStyle.Bold), ForeColor = Tema.Vurgu, Margin = new Padding(0, 0, 0, 6) };
            kutu.Controls.Add(baslik, 0, 0);
            kutu.SetColumnSpan(baslik, 2);

            memMetin.Size = new Size(genislik - 24, 150);
            memMetin.Properties.WordWrap = true;
            memMetin.Properties.ScrollBars = ScrollBars.Vertical;
            memMetin.Properties.NullValuePrompt = "Bu eser için henüz sergi metni yok. \"Yeniden Üret\" ile yapay zekaya yazdırabilirsiniz.";
            memMetin.Margin = new Padding(0, 0, 0, 4);
            memMetin.EditValueChanged += (gonderen, e) => KaydedilmediGoster();
            kutu.Controls.Add(memMetin, 0, 1);
            kutu.SetColumnSpan(memMetin, 2);

            lblKaydedilmedi.Text = "● Kaydedilmedi";
            lblKaydedilmedi.AutoSize = true;
            lblKaydedilmedi.ForeColor = Tema.Hardal;
            lblKaydedilmedi.Font = new Font("Segoe UI", 8.5F);
            lblKaydedilmedi.Visible = false;
            kutu.Controls.Add(lblKaydedilmedi, 0, 2);
            kutu.SetColumnSpan(lblKaydedilmedi, 2);

            btnUret.Text = "Yeniden Üret";
            btnUret.Dock = DockStyle.Fill;
            btnUret.Height = 38;
            btnUret.Appearance.BackColor = Tema.Vurgu;
            btnUret.Appearance.ForeColor = Color.White;
            btnUret.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnUret.Margin = new Padding(0, 4, 4, 0);
            btnUret.Click += async (gonderen, e) => await MetniUret();
            kutu.Controls.Add(btnUret, 0, 3);

            btnAciklamayaKaydet.Text = "Açıklamaya Kaydet";
            btnAciklamayaKaydet.Dock = DockStyle.Fill;
            btnAciklamayaKaydet.Height = 38;
            btnAciklamayaKaydet.Margin = new Padding(4, 4, 0, 0);
            btnAciklamayaKaydet.Click += (gonderen, e) => AciklamayaKaydet();
            kutu.Controls.Add(btnAciklamayaKaydet, 1, 3);

            return kutu;
        }

        /// <summary>Seçili eseri sağdaki panelde gösterir. Seçim yoksa paneli boşaltır.</summary>
        private void DetayGoster()
        {
            if (IsDisposed)
                return;

            _detayEseri = SeciliKayit;
            Eser? e = _detayEseri;

            picDetay.EditValue = e?.Gorsel;
            lblDetayAd.Text = e?.Ad ?? "Eser seçilmedi";
            lblDetaySanatci.Text = e == null ? "" : $"{e.Sanatci?.AdSoyad}{(e.Yil.HasValue ? $" · {e.Yil}" : "")}";

            lblDetayBilgi.Text = e == null ? "" :
                $"Teknik: {Bos(e.Teknik)}\n" +
                $"Boyut: {Bos(e.Boyut)}\n" +
                $"Envanter no: {Bos(e.EnvanterNo)}\n" +
                $"Durum: {e.DurumMetni}  ·  Dönem: {e.Donem}";
            lblDetaySergi.Text = e == null ? "" : $"Sergide: {e.SergiBilgisi}";

            memMetin.EditValue = e?.Aciklama;
            KaydedilmediGoster();

            bool secili = e != null;
            memMetin.Enabled = btnUret.Enabled = btnAciklamayaKaydet.Enabled = btnDetayDuzenle.Enabled = secili;
        }

        private static string Bos(string? metin) => string.IsNullOrWhiteSpace(metin) ? "—" : metin;

        /// <summary>Kutudaki metin, eserin kayıtlı açıklamasından farklıysa "● Kaydedilmedi" yazısı görünsün.</summary>
        private void KaydedilmediGoster()
        {
            string kayitli = _detayEseri?.Aciklama?.Trim() ?? "";
            lblKaydedilmedi.Visible = _detayEseri != null && (memMetin.Text?.Trim() ?? "") != kayitli;
        }

        /// <summary>Yapay zekaya yeni bir sergi metni yazdırır (henüz kaydetmez).</summary>
        private async Task MetniUret()
        {
            if (_detayEseri is not Eser eser)
                return;

            string eskiYazi = btnUret.Text;
            try
            {
                btnUret.Enabled = btnAciklamayaKaydet.Enabled = false;
                btnUret.Text = "Üretiliyor...";
                UseWaitCursor = true;

                memMetin.Text = await _sergiMetni.UretAsync(eser, eser.Sanatci);
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
            finally
            {
                UseWaitCursor = false;
                btnUret.Text = eskiYazi;
                btnUret.Enabled = btnAciklamayaKaydet.Enabled = _detayEseri != null;
            }
        }

        /// <summary>Kutudaki metni eserin açıklaması olarak veritabanına kaydeder (diğer alanlara dokunmaz).</summary>
        private void AciklamayaKaydet()
        {
            if (_detayEseri is not Eser eser)
                return;

            try
            {
                string metin = memMetin.Text?.Trim() ?? "";
                _servis.AciklamaKaydet(eser.Id, metin);
                eser.Aciklama = metin;              // bellekteki listeyi de güncelle (yeniden yüklemeye gerek yok)
                KaydedilmediGoster();
                Mesaj.Bilgi($"\"{eser.Ad}\" için sergi metni kaydedildi.");
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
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
