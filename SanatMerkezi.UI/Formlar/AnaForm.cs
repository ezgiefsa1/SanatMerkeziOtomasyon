using DevExpress.Images;
using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraTabbedMdi;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.UI.Formlar.Gise;
using SanatMerkezi.UI.Formlar.Kayitlar;
using SanatMerkezi.UI.Formlar.Raporlar;
using SanatMerkezi.UI.Formlar.Asistan;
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
    /// </summary>
    public class AnaForm : RibbonForm
    {
        private readonly RibbonControl ribbon = new RibbonControl();
        private readonly RibbonStatusBar durumCubugu = new RibbonStatusBar();
        private readonly XtraTabbedMdiManager sekmeYoneticisi = new XtraTabbedMdiManager();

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
            var sayfa = new RibbonPage("Ana Sayfa");

            var grpGenel = new RibbonPageGroup("Genel");
            grpGenel.ItemLinks.Add(Dugme("Ana Panel", "business objects/bo_dashboard", () => FormAc<AnaPanelForm>()));

            var grpKayitlar = new RibbonPageGroup("Kayıtlar");
            grpKayitlar.ItemLinks.Add(Dugme("Merkezler", "business objects/bo_department", () => FormAc<MerkezListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Sanatçılar", "business objects/bo_employee", () => FormAc<SanatciListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Eserler", "dashboards/images", () => FormAc<EserListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Sergiler", "icon builder/business_presentation", () => FormAc<SergiListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Etkinlikler", "scheduling/calendar", () => FormAc<EtkinlikListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Ziyaretçiler", "business objects/bo_contact", () => FormAc<ZiyaretciListeForm>()));

            var grpGise = new RibbonPageGroup("Gişe");
            grpGise.ItemLinks.Add(Dugme("Bilet Satışı", "dashboards/currency", () => FormAc<GiseForm>()));

            var grpRaporlar = new RibbonPageGroup("Raporlar");
            grpRaporlar.ItemLinks.Add(Dugme("Satış Raporu", "business objects/bo_report", () => FormAc<SatisRaporuForm>()));

            var grpYapayZeka = new RibbonPageGroup("Yapay Zeka");
            grpYapayZeka.ItemLinks.Add(Dugme("AI Asistan", "icon builder/business_idea", () => FormAc<AiAsistanForm>()));

            var grpOturum = new RibbonPageGroup("Oturum");
            grpOturum.ItemLinks.Add(Dugme("Oturumu Kapat", "outlook inspired/close", OturumuKapat));

            sayfa.Groups.AddRange(new[] { grpGenel, grpKayitlar, grpGise, grpRaporlar, grpYapayZeka, grpOturum });
            ribbon.Pages.Add(sayfa);

            // ---------------- DURUM ÇUBUĞU ----------------
            string rol = Oturum.AktifPersonel?.Rol == PersonelRolu.Yonetici ? "Yönetici" : "Gişe Görevlisi";
            durumCubugu.Ribbon = ribbon;
            durumCubugu.ItemLinks.Add(Bilgi($"Kullanıcı: {Oturum.AktifPersonel?.AdSoyad} ({rol})"));
            durumCubugu.ItemLinks.Add(Bilgi("Veritabanı: SQL Server LocalDB"));
            durumCubugu.ItemLinks.Add(Bilgi(DateTime.Today.ToString("d MMMM yyyy, dddd")));

            Controls.Add(ribbon);
            Controls.Add(durumCubugu);
            Ribbon = ribbon;
            StatusBar = durumCubugu;

            sekmeYoneticisi.MdiParent = this;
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
