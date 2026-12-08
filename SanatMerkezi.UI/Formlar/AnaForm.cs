using DevExpress.Utils;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraTabbedMdi;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.UI.Formlar.Kayitlar;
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
            grpGenel.ItemLinks.Add(Dugme("Ana Panel", "Home", () => FormAc<AnaPanelForm>()));

            var grpKayitlar = new RibbonPageGroup("Kayıtlar");
            grpKayitlar.ItemLinks.Add(Dugme("Merkezler", "BOAddress", () => FormAc<MerkezListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Sanatçılar", "BOEmployee", () => FormAc<SanatciListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Eserler", "Picture", () => FormAc<EserListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Sergiler", "BOProduct", () => FormAc<SergiListeForm>()));
            grpKayitlar.ItemLinks.Add(Dugme("Etkinlikler", "Calendar", () => Yakinda("Etkinlikler", 9)));
            grpKayitlar.ItemLinks.Add(Dugme("Ziyaretçiler", "BOContact", () => Yakinda("Ziyaretçiler", 9)));

            var grpGise = new RibbonPageGroup("Gişe");
            grpGise.ItemLinks.Add(Dugme("Bilet Satışı", "Currency", () => Yakinda("Bilet Satışı", 10)));

            var grpYapayZeka = new RibbonPageGroup("Yapay Zeka");
            grpYapayZeka.ItemLinks.Add(Dugme("AI Asistan", "Find", () => Yakinda("AI Asistan", 12)));

            var grpOturum = new RibbonPageGroup("Oturum");
            grpOturum.ItemLinks.Add(Dugme("Oturumu Kapat", "Close", OturumuKapat));

            sayfa.Groups.AddRange(new[] { grpGenel, grpKayitlar, grpGise, grpYapayZeka, grpOturum });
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
        private BarButtonItem Dugme(string baslik, string resim, Action tiklaninca)
        {
            var dugme = new BarButtonItem(ribbon.Manager, baslik)
            {
                RibbonStyle = RibbonItemStyles.Large
            };
            dugme.ImageOptions.ImageUri.Uri = resim;     // DevExpress'in hazır simge kütüphanesinden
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
        public void FormAc<T>() where T : Form, new()
        {
            foreach (Form acikForm in MdiChildren)
            {
                if (acikForm is T)
                {
                    acikForm.Activate();
                    return;
                }
            }

            var form = new T { MdiParent = this };
            form.Show();
        }

        private static void Yakinda(string ekran, int gun)
            => Mesaj.Bilgi($"\"{ekran}\" ekranı planın {gun}. gününde eklenecek.", "Yakında");

        private void OturumuKapat()
        {
            if (!Mesaj.Onay("Oturumu kapatmak istiyor musunuz?"))
                return;

            Oturum.Kapat();
            Application.Restart();     // Uygulama yeniden başlar ve giriş ekranı açılır
        }
    }
}
