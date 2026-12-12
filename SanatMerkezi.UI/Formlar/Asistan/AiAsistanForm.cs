using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.Istisnalar;
using SanatMerkezi.Business.YapayZeka;
using SanatMerkezi.Entities;
using SanatMerkezi.UI.Formlar.Gise;
using SanatMerkezi.UI.Formlar.Kayitlar;
using SanatMerkezi.UI.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Asistan
{
    /// <summary>
    /// AI ASİSTAN — SOHBET EKRANI (taslaktaki "Yapay Zeka Asistanı")
    ///
    ///  ┌─────────────────────────────────────────┬──────────────────────────────┐
    ///  │ Sohbet                                  │ Doğal dille arama            │
    ///  │   (kullanıcı balonu sağda)              │  [ cümle ]  [Ara]            │
    ///  │ (asistan balonu solda) [Gişede aç]      │  filtre çipleri              │
    ///  │   Yanıt hazırlanıyor…                   │  Eser | Sanatçı | Yıl        │
    ///  │ (çipler) Bu ay biten sergiler ...       ├──────────────────────────────┤
    ///  │ [ Asistana bir şey sor… ]   [Gönder]    │ Arka planda ne oluyor?       │
    ///  └─────────────────────────────────────────┴──────────────────────────────┘
    ///
    /// Asıl iş Business katmanında: SohbetServisi (soru + veritabanı bilgisi -> yanıt) ve
    /// DogalDilAramaServisi (cümle -> filtre -> LINQ). Bu form sadece gösterir ve await ile bekler.
    /// İki servis de aynı IYapayZekaServisi nesnesini kullanır (bağımlılık enjeksiyonu).
    /// </summary>
    public class AiAsistanForm : XtraForm, IEkranIslemleri
    {
        private const int Bosluk = 18;

        private readonly IYapayZekaServisi _yapayZeka;
        private readonly SohbetServisi _sohbet;
        private readonly DogalDilAramaServisi _arama;

        // Sohbet
        private readonly Panel sohbetAlani = new Panel();
        private readonly List<Control> _mesajlar = new();
        private readonly LabelControl lblHazirlaniyor = new LabelControl();
        private readonly System.Windows.Forms.Timer zamanlayici = new System.Windows.Forms.Timer { Interval = 450 };
        private readonly FlowLayoutPanel cipler = new FlowLayoutPanel();
        private readonly TextEdit txtSoru = new TextEdit();
        private readonly SimpleButton btnGonder = new SimpleButton();

        // Doğal dille arama
        private readonly TextEdit txtArama = new TextEdit();
        private readonly SimpleButton btnAra = new SimpleButton();
        private readonly Label lblFiltreBasligi = new Label();
        private readonly FlowLayoutPanel filtreCipleri = new FlowLayoutPanel();
        private readonly GridControl tabloSonuc = new GridControl();
        private readonly GridView gorunumSonuc = new GridView();

        public AiAsistanForm()
        {
            Text = "AI Asistan";

            _yapayZeka = new GeminiServisi();
            _sohbet = new SohbetServisi(_yapayZeka);
            _arama = new DogalDilAramaServisi(_yapayZeka);

            ArayuzuOlustur();
            KarsilamaMesaji();

            Islemler = new List<EkranIslemi>
            {
                new("Yeni Sohbet", "Refresh", YeniSohbet, "Sohbet")
            };
        }

        public IReadOnlyList<EkranIslemi> Islemler { get; }

        public string SeritSekmesi => "Yapay Zeka";

        // ===================================================================
        //  ARAYÜZ
        // ===================================================================

        private void ArayuzuOlustur()
        {
            BackColor = Tema.Zemin;

            var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, Padding = new Padding(24, 16, 24, 16), BackColor = Tema.Zemin };
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));      // taslakta 3 : 2
            govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            govde.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var baslik = new Panel { Dock = DockStyle.Fill, Height = 64, BackColor = Tema.Zemin, Margin = new Padding(0, 0, 0, 8) };
            baslik.Controls.Add(new Label { Text = "Yapay Zeka Asistanı", AutoSize = true, Location = new Point(0, 0), Font = new Font("Segoe UI", 18F, FontStyle.Bold), ForeColor = Tema.Metin });
            baslik.Controls.Add(new Label { Text = "Veritabanındaki etkinlik ve sergileri bilerek soruları yanıtlar, ziyaretçiye öneri üretir.", AutoSize = true, Location = new Point(2, 36), Font = new Font("Segoe UI", 10F), ForeColor = Tema.IkincilMetin });
            govde.Controls.Add(baslik, 0, 0);
            govde.SetColumnSpan(baslik, 2);

            govde.Controls.Add(SohbetBolumu(), 0, 1);

            var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Margin = new Padding(10, 0, 0, 0), BackColor = Tema.Zemin };
            sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 205));
            sag.Controls.Add(AramaBolumu(), 0, 0);
            sag.Controls.Add(ArkaPlanKutusu(), 0, 1);
            govde.Controls.Add(sag, 1, 1);

            Controls.Add(govde);
        }

        /// <summary>Beyaz, ince çerçeveli kutu (taslaktaki kartlar).</summary>
        private static Panel Kutu(Padding icBosluk, Padding disBosluk)
        {
            var kutu = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart, Padding = icBosluk, Margin = disBosluk };
            kutu.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Tema.Cerceve);
                e.Graphics.DrawRectangle(kalem, 0, 0, kutu.Width - 1, kutu.Height - 1);
            };
            kutu.Resize += (gonderen, e) => kutu.Invalidate();
            return kutu;
        }

        /// <summary>Bölüm başlığı: solda kalın başlık, sağda küçük bir teknik etiket (çip).</summary>
        private static Panel BolumBasligi(string baslik, string etiket, bool altCizgi)
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = altCizgi ? 56 : 44, BackColor = Tema.Kart };
            var lbl = new Label { Text = baslik, AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = Tema.Metin, Location = new Point(altCizgi ? Bosluk : 0, altCizgi ? 16 : 4) };
            var cip = new Cip(etiket, tiklanabilir: false) { Anchor = AnchorStyles.Top | AnchorStyles.Right };
            panel.Controls.Add(lbl);
            panel.Controls.Add(cip);
            panel.Resize += (gonderen, e) => cip.Location = new Point(panel.Width - cip.Width - (altCizgi ? Bosluk : 0), altCizgi ? 17 : 6);
            if (altCizgi)
                panel.Paint += (gonderen, e) =>
                {
                    using var kalem = new Pen(Tema.ZeminKoyu);
                    e.Graphics.DrawLine(kalem, 0, panel.Height - 1, panel.Width, panel.Height - 1);
                };
            return panel;
        }

        // ---------------- Sol: sohbet ----------------

        private Control SohbetBolumu()
        {
            var kutu = Kutu(new Padding(1), new Padding(0, 0, 10, 0));

            // Mesajların aktığı alan (kaydırılabilir)
            sohbetAlani.Dock = DockStyle.Fill;
            sohbetAlani.AutoScroll = true;
            sohbetAlani.BackColor = Tema.Kart;
            sohbetAlani.AutoScrollMargin = new Size(0, Bosluk);
            sohbetAlani.ClientSizeChanged += (gonderen, e) => MesajlariYerlestir();

            lblHazirlaniyor.AllowHtmlString = true;
            lblHazirlaniyor.Appearance.Font = new Font("Segoe UI", 10F);
            lblHazirlaniyor.Appearance.ForeColor = Tema.IkincilMetin;
            lblHazirlaniyor.Appearance.BackColor = Tema.Kart;
            zamanlayici.Tick += (gonderen, e) => HazirlaniyorYaz(!_noktaAcik);

            // Alt: öneri çipleri + soru kutusu
            var alt = new Panel { Dock = DockStyle.Bottom, Height = 132, BackColor = Tema.Kart, Padding = new Padding(Bosluk, 14, Bosluk, 16) };
            alt.Paint += (gonderen, e) =>
            {
                using var kalem = new Pen(Tema.ZeminKoyu);
                e.Graphics.DrawLine(kalem, 0, 0, alt.Width, 0);
            };

            cipler.Dock = DockStyle.Top;
            cipler.Height = 50;
            cipler.WrapContents = false;
            cipler.BackColor = Tema.Kart;
            cipler.Controls.Add(OneriCipi("Bu ay biten sergiler", () => _ = Gonder("Bu ay biten sergiler hangileri?")));
            cipler.Controls.Add(OneriCipi("En çok satan etkinlik", () => _ = Gonder("En çok bilet satılan etkinlik hangisi?")));
            cipler.Controls.Add(OneriCipi("Eser için sergi metni yaz", EserlereGit));
            cipler.Controls.Add(OneriCipi("Ziyaretçiye öneri", ZiyaretciOnerisineGit));

            var girisSatiri = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Kart };
            txtSoru.Dock = DockStyle.Fill;
            txtSoru.Properties.AutoHeight = false;
            txtSoru.Properties.Appearance.Font = new Font("Segoe UI", 11F);
            txtSoru.Properties.NullValuePrompt = "Asistana bir şey sor…";
            txtSoru.Properties.MaxLength = SohbetServisi.EnFazlaSoruUzunlugu;
            txtSoru.KeyDown += (gonderen, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;          // "dıt" sesini engelle
                    _ = Gonder(txtSoru.Text);
                }
            };

            btnGonder.Text = "Gönder";
            btnGonder.Dock = DockStyle.Right;
            btnGonder.Width = 118;
            btnGonder.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnGonder.Appearance.ForeColor = Color.White;
            btnGonder.Appearance.BackColor = Tema.Vurgu;
            btnGonder.Click += (gonderen, e) => _ = Gonder(txtSoru.Text);

            var aralik = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Tema.Kart };
            girisSatiri.Controls.Add(txtSoru);
            girisSatiri.Controls.Add(aralik);
            girisSatiri.Controls.Add(btnGonder);

            alt.Controls.Add(girisSatiri);
            alt.Controls.Add(cipler);

            // Dock sırası: önce Fill, sonra kenarlar (sondan eklenen önce yerleşir)
            kutu.Controls.Add(sohbetAlani);
            kutu.Controls.Add(alt);
            kutu.Controls.Add(BolumBasligi("Sohbet", _yapayZeka.SaglayiciAdi, altCizgi: true));
            return kutu;
        }

        private static Cip OneriCipi(string metin, Action tiklaninca)
        {
            var cip = new Cip(metin, tiklanabilir: true);
            cip.Click += (gonderen, e) => tiklaninca();
            return cip;
        }

        // ---------------- Sağ üst: doğal dille arama ----------------

        private Control AramaBolumu()
        {
            var kutu = Kutu(new Padding(Bosluk, 14, Bosluk, Bosluk), new Padding(0, 0, 0, 16));

            var girisSatiri = new Panel { Dock = DockStyle.Top, Height = 54, BackColor = Tema.Kart, Padding = new Padding(0, 6, 0, 6) };
            txtArama.Dock = DockStyle.Fill;
            txtArama.Properties.AutoHeight = false;
            txtArama.Properties.Appearance.Font = new Font("Segoe UI", 10.5F);
            txtArama.Properties.NullValuePrompt = "ör. 19. yüzyıl yağlıboya eserler";
            txtArama.KeyDown += (gonderen, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    _ = Ara();
                }
            };
            btnAra.Text = "Ara";
            btnAra.Dock = DockStyle.Right;
            btnAra.Width = 80;
            btnAra.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            btnAra.ImageOptions.ImageUri.Uri = "Find;Size16x16";
            btnAra.Click += (gonderen, e) => _ = Ara();
            girisSatiri.Controls.Add(txtArama);
            girisSatiri.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Tema.Kart });
            girisSatiri.Controls.Add(btnAra);

            lblFiltreBasligi.Dock = DockStyle.Top;
            lblFiltreBasligi.Height = 28;
            lblFiltreBasligi.TextAlign = ContentAlignment.MiddleLeft;
            lblFiltreBasligi.Font = new Font("Segoe UI", 9F);
            lblFiltreBasligi.ForeColor = Tema.IkincilMetin;
            lblFiltreBasligi.Text = "Bir cümle yazın; yapay zeka onu filtrelere çevirir, eserleri program süzer.";

            filtreCipleri.Dock = DockStyle.Top;
            filtreCipleri.AutoSize = true;
            filtreCipleri.MinimumSize = new Size(0, 8);
            filtreCipleri.BackColor = Tema.Kart;
            filtreCipleri.Padding = new Padding(0, 0, 0, 6);

            tabloSonuc.Dock = DockStyle.Fill;
            tabloSonuc.MainView = gorunumSonuc;
            tabloSonuc.ViewCollection.Add(gorunumSonuc);
            gorunumSonuc.GridControl = tabloSonuc;
            gorunumSonuc.OptionsBehavior.Editable = false;
            gorunumSonuc.OptionsBehavior.AutoPopulateColumns = false;
            gorunumSonuc.OptionsView.ShowGroupPanel = false;
            gorunumSonuc.OptionsView.ShowAutoFilterRow = false;
            gorunumSonuc.OptionsDetail.EnableMasterViewMode = false;     // Eser.Sergiler listesi için "+" çıkmasın
            gorunumSonuc.OptionsCustomization.AllowGroup = false;
            gorunumSonuc.Columns.AddVisible(nameof(Eser.Ad), "Eser").Width = 170;
            gorunumSonuc.Columns.AddVisible("Sanatci.AdSoyad", "Sanatçı").Width = 140;
            gorunumSonuc.Columns.AddVisible(nameof(Eser.Yil), "Yıl").Width = 60;
            gorunumSonuc.OptionsView.ColumnAutoWidth = true;
            gorunumSonuc.CustomDrawEmptyForeground += (gonderen, e) =>
            {
                if (tabloSonuc.DataSource is List<Eser> { Count: 0 })
                    e.Appearance.DrawString(e.Cache, "Bu filtrelere uyan eser bulunamadı.", e.Bounds);
            };
            Tema.TabloStili(gorunumSonuc);

            kutu.Controls.Add(tabloSonuc);
            kutu.Controls.Add(filtreCipleri);
            kutu.Controls.Add(lblFiltreBasligi);
            kutu.Controls.Add(girisSatiri);
            kutu.Controls.Add(BolumBasligi("Doğal dille arama", "AI → filtre → LINQ", altCizgi: false));
            return kutu;
        }

        // ---------------- Sağ alt: arka planda ne oluyor? ----------------

        private static Control ArkaPlanKutusu()
        {
            var kutu = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Metin, Padding = new Padding(Bosluk), Margin = Padding.Empty };

            const string kod = "<color=159,211,206>";
            var lbl = new LabelControl
            {
                Dock = DockStyle.Fill,
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "<size=+2><b><color=255,255,255>Arka planda ne oluyor?</color></b></size>\n\n" +
                       "1.  Uygulama ilgili kayıtları EF Core ile çeker.\n" +
                       $"2.  {kod}IYapayZekaServisi</color> soruyu + kayıtları API'ye gönderir.\n" +
                       $"3.  Yanıt ekrana yazılır; API anahtarı {kod}appsettings.json</color>'da, .gitignore'da.\n" +
                       "4.  Aramada yapay zeka sadece cümleyi filtreye çevirir; eserleri program LINQ ile süzer."
            };
            lbl.Appearance.Font = new Font("Segoe UI", 9.75F);
            lbl.Appearance.ForeColor = Color.FromArgb(0xED, 0xEA, 0xE3);
            lbl.Appearance.BackColor = Tema.Metin;
            lbl.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            lbl.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
            kutu.Controls.Add(lbl);
            return kutu;
        }

        // ===================================================================
        //  SOHBET
        // ===================================================================

        private void KarsilamaMesaji()
        {
            string metin = "Merhaba! Etkinlikler, sergiler ve eserler hakkında soru sorabilirsiniz. Örneğin:\n" +
                           "- Bu cumartesi 7 ve 10 yaşında iki çocuklu bir aile geliyor, ne önerirsin?\n" +
                           "- Hangi etkinlikte yer kalmadı?\n" +
                           "Önerdiğim etkinlikleri **Gişede aç** düğmesiyle doğrudan satışa açabilirsiniz.";
            if (!_yapayZeka.HazirMi)
                metin += "\n\n**Uyarı:** appsettings.json dosyasında API anahtarı tanımlı değil; yanıt alınamaz.";
            MesajEkle(new SohbetBalonu(false, metin));
        }

        private void MesajEkle(Control mesaj)
        {
            _mesajlar.Add(mesaj);
            sohbetAlani.Controls.Add(mesaj);
            MesajlariYerlestir();
            sohbetAlani.ScrollControlIntoView(mesaj);
        }

        private void MesajKaldir(Control mesaj)
        {
            _mesajlar.Remove(mesaj);
            sohbetAlani.Controls.Remove(mesaj);
            MesajlariYerlestir();
        }

        /// <summary>
        /// Balonları alt alta dizer: kullanıcınınkiler sağa, asistanınkiler sola yaslı.
        /// Konumlara AutoScrollPosition eklenir; alan kaydırılmışken de doğru yere yerleşsinler.
        /// </summary>
        private void MesajlariYerlestir()
        {
            // Dikey kaydırma çubuğunun yeri baştan ayrılır; çubuk çıkınca balonlar taşıp yatay çubuk açmasın
            int genislik = sohbetAlani.Width - 2 * Bosluk - SystemInformation.VerticalScrollBarWidth - 2;
            if (genislik < 100)
                return;

            sohbetAlani.SuspendLayout();
            int y = 20;
            foreach (Control mesaj in _mesajlar)
            {
                if (mesaj is SohbetBalonu balon)
                    balon.Yerlestir((int)(genislik * (balon.KullaniciMi ? 0.75 : 0.82)));
                int x = mesaj is SohbetBalonu { KullaniciMi: true } ? Bosluk + genislik - mesaj.Width : Bosluk;
                mesaj.Location = new Point(x, y + sohbetAlani.AutoScrollPosition.Y);
                y += mesaj.Height + 16;
            }
            sohbetAlani.ResumeLayout();
        }

        private bool _noktaAcik;

        /// <summary>"● Yanıt hazırlanıyor…" — nokta yanıp söner (zamanlayıcı).</summary>
        private void HazirlaniyorYaz(bool noktaAcik)
        {
            _noktaAcik = noktaAcik;
            Color nokta = noktaAcik ? Tema.Vurgu : Tema.VurguAcik;
            lblHazirlaniyor.Text = $"<color={nokta.R},{nokta.G},{nokta.B}>●</color>  Yanıt hazırlanıyor…";
        }

        private bool _bekleniyor;

        /// <summary>
        /// Soruyu gönderir. async: yapay zeka birkaç saniye düşünürken ekran donmaz,
        /// "Yanıt hazırlanıyor…" göstergesi yanıp söner.
        /// </summary>
        private async Task Gonder(string soru)
        {
            soru = soru.Trim();
            if (_bekleniyor || soru.Length == 0)
                return;

            _bekleniyor = true;
            GirisiKilitle(true);
            txtSoru.Text = "";
            MesajEkle(new SohbetBalonu(true, soru));
            HazirlaniyorYaz(true);
            MesajEkle(lblHazirlaniyor);
            zamanlayici.Start();

            try
            {
                SohbetYaniti yanit = await _sohbet.SorAsync(soru);

                var eylemler = yanit.OnerilenEtkinlikler
                    .Select(e => ($"Gişede aç · {e.Ad} ({e.Tarih:dd.MM HH:mm})", (Action)(() => GiseyeGit(e))))
                    .ToList();
                YanitiGoster(new SohbetBalonu(false, yanit.Metin, eylemler));
            }
            catch (SanatMerkeziException ex)
            {
                // Beklenen hatalar (anahtar yok, kota, boş soru...) sohbetin içinde gösterilir
                YanitiGoster(new SohbetBalonu(false, $"**Yanıt alınamadı.** {ex.Message}"));
            }
            catch (Exception ex)
            {
                YanitiGoster(new SohbetBalonu(false, "**Yanıt alınamadı.** Beklenmeyen bir hata oluştu."));
                Mesaj.HataGoster(ex);
            }
            finally
            {
                _bekleniyor = false;
                GirisiKilitle(false);
                txtSoru.Focus();
            }
        }

        private void YanitiGoster(SohbetBalonu balon)
        {
            zamanlayici.Stop();
            MesajKaldir(lblHazirlaniyor);
            MesajEkle(balon);
        }

        private void GirisiKilitle(bool kilitli)
        {
            txtSoru.Enabled = !kilitli;
            btnGonder.Enabled = !kilitli;
            foreach (Control cip in cipler.Controls)
                cip.Enabled = !kilitli;
        }

        private void YeniSohbet()
        {
            if (_bekleniyor)
                return;
            _sohbet.Temizle();
            foreach (Control mesaj in _mesajlar.ToList())
            {
                sohbetAlani.Controls.Remove(mesaj);
                if (mesaj != lblHazirlaniyor)
                    mesaj.Dispose();
            }
            _mesajlar.Clear();
            KarsilamaMesaji();
        }

        // ---------------- Başka ekranlara geçiş ----------------

        /// <summary>Gişe ekranını açar; önerilen etkinlik hazır seçili gelir.</summary>
        private void GiseyeGit(Etkinlik etkinlik)
        {
            if (MdiParent is AnaForm anaForm)
                anaForm.FormAc<GiseForm>().Hazirla(etkinlik.Id);
        }

        /// <summary>Sergi metni, eserin detay panelindeki yapay zeka kutusunda üretilip kaydediliyor.</summary>
        private void EserlereGit()
        {
            if (MdiParent is AnaForm anaForm)
                anaForm.FormAc<EserListeForm>();
        }

        private void ZiyaretciOnerisineGit()
        {
            if (MdiParent is AnaForm anaForm)
                anaForm.FormAc<ZiyaretciOneriForm>();
        }

        // ===================================================================
        //  DOĞAL DİLLE ARAMA
        // ===================================================================

        private async Task Ara()
        {
            string sorgu = txtArama.Text.Trim();
            if (sorgu.Length == 0 || !btnAra.Enabled)
                return;

            btnAra.Enabled = false;
            txtArama.Enabled = false;
            lblFiltreBasligi.Text = "Yapay zeka cümleyi filtrelere çeviriyor…";
            FiltreCipleriniTemizle();
            try
            {
                AramaSonucu sonuc = await _arama.AraAsync(sorgu);

                if (sonuc.Filtre.BosMu)
                    lblFiltreBasligi.Text = "Cümleden filtre çıkarılamadı; tüm eserler gösteriliyor.";
                else
                {
                    lblFiltreBasligi.Text = $"AI sorguyu filtrelere çevirdi ({sonuc.Eserler.Count} eser):";
                    foreach (string etiket in sonuc.Filtre.Etiketler())
                        filtreCipleri.Controls.Add(new Cip(etiket, tiklanabilir: false));
                }
                tabloSonuc.DataSource = sonuc.Eserler;
            }
            catch (SanatMerkeziException ex)
            {
                lblFiltreBasligi.Text = ex.Message;
                tabloSonuc.DataSource = null;
            }
            catch (Exception ex)
            {
                lblFiltreBasligi.Text = "Arama yapılamadı.";
                Mesaj.HataGoster(ex);
            }
            finally
            {
                btnAra.Enabled = true;
                txtArama.Enabled = true;
            }
        }

        private void FiltreCipleriniTemizle()
        {
            foreach (Control cip in filtreCipleri.Controls.Cast<Control>().ToList())
                cip.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                zamanlayici.Dispose();
                if (!_mesajlar.Contains(lblHazirlaniyor))
                    lblHazirlaniyor.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
