using DevExpress.Images;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraTabbedMdi;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.UI.Formlar.Gise;
using SanatMerkezi.UI.Formlar.Kayitlar;
using SanatMerkezi.UI.Formlar.Raporlar;
using SanatMerkezi.UI.Formlar.Asistan;
using SanatMerkezi.UI.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar
{
    /// <summary>
    /// ANA FORM - Ribbon menülü ana pencere
    ///
    /// RibbonForm: DevExpress'in Office tarzı şeritli (ribbon) penceresi.
    /// XtraTabbedMdiManager: Açılan her ekran (Merkezler, Eserler...) ana pencerenin
    /// içinde ayrı bir SEKME olarak açılır. (MDI = Multiple Document Interface)
    /// RibbonStatusBar: Alttaki durum çubuğu (giriş yapan kullanıcı, veritabanı).
    /// AccordionControl: Soldaki menü (tasarım taslağındaki gibi). Şeritle aynı ekranları açar;
    ///   hangi sekme açıksa menüde o satır seçili görünür.
    /// </summary>
    public class AnaForm : RibbonForm
    {
        private readonly RibbonControl ribbon = new RibbonControl();
        private readonly RibbonStatusBar durumCubugu = new RibbonStatusBar();
        private readonly XtraTabbedMdiManager sekmeYoneticisi = new XtraTabbedMdiManager();
        private readonly AccordionControl menu = new AccordionControl();

        // Şerit sekmeleri
        private RibbonPage sayfaGiris = null!, sayfaKayitlar = null!, sayfaRaporlar = null!, sayfaYapayZeka = null!;
        private RibbonPageGroup grpKayitIpucu = null!;

        // Açık ekrana göre şeride eklenen (ekran değişince silinen) gruplar ve düğmeler
        private readonly List<RibbonPageGroup> dinamikGruplar = new();
        private readonly List<BarItem> dinamikDugmeler = new();

        // Hangi form türü menüde hangi satıra karşılık geliyor (sekme değişince menüyü eşlemek için)
        private readonly Dictionary<Type, AccordionControlElement> menuOgeleri = new();

        public AnaForm()
        {
            ArayuzuOlustur();
            Load += (gonderen, e) => FormAc<AnaPanelForm>();     // açılışta ana panel gelsin
        }

        private void ArayuzuOlustur()
        {
            Text = "Sanat Merkezi Otomasyonu";
            IsMdiContainer = true;
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1000, 650);

            ribbon.ShowApplicationButton = DefaultBoolean.False;
            ribbon.ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden;

            // ---------------- ŞERİT (RIBBON) ----------------
            // Taslaktaki gibi 4 sekme. Ekranlar arası geçiş soldaki menüden yapılıyor;
            // şeritte o an açık ekranın İŞLEMLERİ duruyor (Yeni, Düzenle, Sil, Excel'e Aktar...).
            sayfaGiris = new RibbonPage("Giriş");
            sayfaKayitlar = new RibbonPage("Kayıtlar");
            sayfaRaporlar = new RibbonPage("Raporlar");
            sayfaYapayZeka = new RibbonPage("Yapay Zeka");

            var grpGenel = new RibbonPageGroup("Genel");
            grpGenel.ItemLinks.Add(Dugme("Ana Panel", "business objects/bo_dashboard", () => FormAc<AnaPanelForm>()));
            grpGenel.ItemLinks.Add(Dugme("Bilet Satışı", "dashboards/currency", () => FormAc<GiseForm>()));
            var grpOturum = new RibbonPageGroup("Oturum");
            grpOturum.ItemLinks.Add(Dugme("Oturumu Kapat", "outlook inspired/close", OturumuKapat));
            sayfaGiris.Groups.AddRange(new[] { grpGenel, grpOturum });

            // Kayıtlar sekmesi: açık kayıt ekranının işlemleriyle dinamik olarak dolar (IslemleriGuncelle).
            // Hiç kayıt ekranı açık değilse sadece bir ipucu görünür.
            grpKayitIpucu = new RibbonPageGroup("Kayıtlar");
            var ipucu = new BarStaticItem { Caption = "Soldaki menüden bir kayıt ekranı açın (Merkezler, Eserler...)." };
            ribbon.Items.Add(ipucu);
            grpKayitIpucu.ItemLinks.Add(ipucu);
            sayfaKayitlar.Groups.Add(grpKayitIpucu);

            var grpRaporlar = new RibbonPageGroup("Raporlar");
            grpRaporlar.ItemLinks.Add(Dugme("Satış Raporu", "business objects/bo_report", () => FormAc<SatisRaporuForm>()));
            sayfaRaporlar.Groups.Add(grpRaporlar);

            var grpYapayZeka = new RibbonPageGroup("Yapay Zeka");
            grpYapayZeka.ItemLinks.Add(Dugme("AI Asistan", "icon builder/business_idea", () => FormAc<AiAsistanForm>()));
            grpYapayZeka.ItemLinks.Add(Dugme("Ziyaretçiye Öneri", "business objects/bo_contact", () => FormAc<ZiyaretciOneriForm>()));
            grpYapayZeka.ItemLinks.Add(Dugme("Sergi Metni Üret", "dashboards/images", () => FormAc<EserListeForm>()));
            sayfaYapayZeka.Groups.Add(grpYapayZeka);

            foreach (RibbonPage sekme in new[] { sayfaGiris, sayfaKayitlar, sayfaRaporlar, sayfaYapayZeka })
                ribbon.Pages.Add(sekme);

            // ---------------- DURUM ÇUBUĞU ----------------
            string rol = Oturum.AktifPersonel?.Rol == PersonelRolu.Yonetici ? "Yönetici" : "Gişe Görevlisi";
            durumCubugu.Ribbon = ribbon;
            durumCubugu.ItemLinks.Add(Bilgi($"Kullanıcı: {Oturum.AktifPersonel?.AdSoyad} ({rol})"));
            durumCubugu.ItemLinks.Add(Bilgi("Veritabanı: SQL Server LocalDB"));
            durumCubugu.ItemLinks.Add(Bilgi(DateTime.Today.ToString("d MMMM yyyy, dddd")));

            // ---------------- SOL MENÜ ----------------
            MenuyuOlustur();

            // Yerleşim sırası: sondan eklenen önce yerleşir -> durum çubuğu (en alt, tam genişlik),
            // şerit (en üst, tam genişlik), sonra menü (aradaki alanın solu). Kalan alan sekmelere kalır.
            Controls.Add(menu);
            Controls.Add(ribbon);
            Controls.Add(durumCubugu);
            Ribbon = ribbon;
            StatusBar = durumCubugu;

            sekmeYoneticisi.MdiParent = this;
            sekmeYoneticisi.SelectedPageChanged += (gonderen, e) =>
            {
                MenuyuEsle();
                IslemleriGuncelle();
            };
            // Son sekme de kapanınca şerit temizlensin
            sekmeYoneticisi.PageRemoved += (gonderen, e) => IslemleriGuncelle();
        }

        /// <summary>Taslaktaki sırayla sol menü. Her satır şeritteki düğmeyle aynı ekranı açar.</summary>
        private void MenuyuOlustur()
        {
            menu.Dock = DockStyle.Left;
            menu.Width = 230;
            menu.AllowItemSelection = true;              // tıklanan satır seçili (vurgu renginde) kalsın
            // Taslaktaki gibi: beyaz menü, seçili satırın zemini yeşil, yazısı beyaz ve kalın
            menu.Appearance.AccordionControl.BackColor = Tema.Kart;
            menu.Appearance.Item.Normal.Font = new Font("Segoe UI", 10.5F);
            menu.Appearance.Item.Normal.ForeColor = Tema.Metin;
            menu.Appearance.Item.Hovered.BackColor = Tema.ZeminKoyu;
            menu.Appearance.Item.Pressed.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            menu.Appearance.Item.Pressed.BackColor = Tema.Vurgu;
            menu.Appearance.Item.Pressed.ForeColor = Color.White;

            var baslik = new AccordionControlElement(ElementStyle.Group) { Text = "MENÜ", Expanded = true };
            baslik.Appearance.Normal.ForeColor = Tema.IkincilMetin;
            menu.Elements.Add(baslik);

            MenuOgesi<AnaPanelForm>(baslik, "Ana Panel", "business objects/bo_dashboard");
            MenuOgesi<MerkezListeForm>(baslik, "Merkezler", "business objects/bo_department");
            MenuOgesi<SergiListeForm>(baslik, "Sergiler", "icon builder/business_presentation");
            MenuOgesi<EserListeForm>(baslik, "Eserler", "dashboards/images");
            MenuOgesi<SanatciListeForm>(baslik, "Sanatçılar", "business objects/bo_employee");
            MenuOgesi<EtkinlikListeForm>(baslik, "Etkinlikler", "scheduling/calendar");
            MenuOgesi<GiseForm>(baslik, "Gişe / Bilet", "dashboards/currency");
            MenuOgesi<ZiyaretciListeForm>(baslik, "Ziyaretçiler", "business objects/bo_contact");
            MenuOgesi<SatisRaporuForm>(baslik, "Satış Raporu", "business objects/bo_report");
            MenuOgesi<AiAsistanForm>(baslik, "AI Asistan", "icon builder/business_idea");
        }

        /// <summary>
        /// GENERIC: Menüye "T formunu açan" bir satır ekler ve satırı T türüyle eşler.
        /// Şerit düğmeleriyle aynı FormAc&lt;T&gt;() metodunu kullanıyor; kod tekrarı yok.
        /// </summary>
        private void MenuOgesi<T>(AccordionControlElement grup, string baslik, string svgSimge) where T : Form, new()
        {
            var oge = new AccordionControlElement(ElementStyle.Item) { Text = baslik };
            oge.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage($"svgimages/{svgSimge}.svg".Replace(" ", "%20"));
            oge.ImageOptions.SvgImageSize = new Size(20, 20);
            oge.Click += (gonderen, e) => FormAc<T>();
            grup.Elements.Add(oge);
            menuOgeleri[typeof(T)] = oge;
        }

        /// <summary>
        /// Açık ekranın işlemlerini şeride dizer.
        /// Ekran IEkranIslemleri arayüzünü uyguluyorsa (tüm liste ekranları ve Satış Raporu) işlemleri
        /// gruplarına göre ("Kayıt", "Dışa Aktar", "Görünüm"...) ilgili sekmeye eklenir ve o sekme seçilir.
        /// Ana form ekranın gerçek türünü bilmez; sadece arayüze bakar (çok biçimlilik).
        /// </summary>
        private void IslemleriGuncelle()
        {
            // Önceki ekranın düğmelerini kaldır
            foreach (RibbonPageGroup grup in dinamikGruplar)
                grup.Page?.Groups.Remove(grup);
            foreach (BarItem dugme in dinamikDugmeler)
            {
                ribbon.Items.Remove(dugme);
                dugme.Dispose();
            }
            dinamikGruplar.Clear();
            dinamikDugmeler.Clear();

            Form? aktif = sekmeYoneticisi.SelectedPage?.MdiChild;

            if (aktif is IEkranIslemleri ekran)
            {
                RibbonPage sayfa = ekran.SeritSekmesi switch
                {
                    "Giriş" => sayfaGiris,
                    "Raporlar" => sayfaRaporlar,
                    "Yapay Zeka" => sayfaYapayZeka,
                    _ => sayfaKayitlar
                };
                foreach (var grup in ekran.Islemler.GroupBy(i => i.Grup))
                {
                    var ribbonGrubu = new RibbonPageGroup(grup.Key);
                    foreach (EkranIslemi islem in grup)
                    {
                        var dugme = new BarButtonItem(ribbon.Manager, islem.Baslik) { RibbonStyle = RibbonItemStyles.Large };
                        dugme.ImageOptions.ImageUri.Uri = islem.Simge;       // 16 ve 32 piksellik hali kendiliğinden
                        dugme.ItemClick += (gonderen, e) => islem.Calistir();
                        ribbonGrubu.ItemLinks.Add(dugme);
                        dinamikDugmeler.Add(dugme);
                    }
                    sayfa.Groups.Add(ribbonGrubu);
                    dinamikGruplar.Add(ribbonGrubu);
                }
                grpKayitIpucu.Visible = sayfa != sayfaKayitlar;
                ribbon.SelectedPage = sayfa;
            }
            else
            {
                grpKayitIpucu.Visible = true;
                // İşlem vermeyen ekranlarda ilgili sekmeye geç
                ribbon.SelectedPage = sayfaGiris;
            }
        }

        /// <summary>Açık sekme değişince (şeritten açılsa bile) menüde o ekranın satırını seç.</summary>
        private void MenuyuEsle()
        {
            Form? aktif = sekmeYoneticisi.SelectedPage?.MdiChild;
            if (aktif != null && menuOgeleri.TryGetValue(aktif.GetType(), out AccordionControlElement? oge))
                menu.SelectedElement = oge;
        }

        /// <summary>
        /// Şeride büyük bir düğme ekler.
        /// "Action" (parametresiz metot) alması sayesinde her düğmenin ne yapacağını
        /// tek satırda, lambda ifadesiyle verebiliyoruz:  () => FormAc&lt;AnaPanelForm&gt;()
        /// </summary>
        /// <param name="svgSimge">DevExpress simge kütüphanesindeki SVG yolu (svgimages/ ve .svg olmadan),
        /// ör. "business objects/bo_employee". SVG simgeler her ekran ölçeğinde keskin görünür.</param>
        private BarButtonItem Dugme(string baslik, string svgSimge, Action tiklaninca)
        {
            var dugme = new BarButtonItem(ribbon.Manager, baslik)
            {
                RibbonStyle = RibbonItemStyles.Large
            };
            // Kütüphane, yollardaki boşlukları "%20" olarak saklıyor ("business objects" -> "business%20objects")
            string yol = $"svgimages/{svgSimge}.svg".Replace(" ", "%20");
            dugme.ImageOptions.SvgImage = ImageResourceCache.Default.GetSvgImage(yol);
            dugme.ItemClick += (gonderen, e) => tiklaninca();
            return dugme;
        }

        private BarStaticItem Bilgi(string metin)
        {
            var oge = new BarStaticItem { Caption = metin };
            ribbon.Items.Add(oge);
            return oge;
        }

        /// <summary>
        /// GENERIC METOT + KISITLAR
        ///   where T : Form  -> T bir form olmalı
        ///   new()           -> T'nin parametresiz yapıcısı olmalı (new T() yazabilmek için)
        ///
        /// Aynı ekran zaten açıksa ikinci kez açmaz, o sekmeye geçer.
        /// Her ekran için ayrı "MerkezleriAc", "EserleriAc" metotları yazmak yerine tek metot:
        ///     FormAc&lt;MerkezListeForm&gt;();   FormAc&lt;EserListeForm&gt;(); ...
        /// </summary>
        public T FormAc<T>() where T : Form, new()
        {
            foreach (Form acikForm in MdiChildren)
            {
                if (acikForm is T acik)
                {
                    acik.Activate();
                    return acik;
                }
            }

            var form = new T { MdiParent = this };
            form.Show();
            return form;
        }

        private void OturumuKapat()
        {
            if (!Mesaj.Onay("Oturumu kapatmak istiyor musunuz?"))
                return;

            Oturum.Kapat();
            Application.Restart();     // Uygulama yeniden başlar ve giriş ekranı açılır
        }
    }
}
