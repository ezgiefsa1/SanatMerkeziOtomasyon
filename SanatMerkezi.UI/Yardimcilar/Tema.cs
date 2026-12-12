using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;

namespace SanatMerkezi.UI.Yardimcilar
{
    /// <summary>
    /// UYGULAMANIN RENK TEMASI (tasarım taslağındaki "Atölye" paleti)
    ///
    /// Renkler tek yerde, sabit (static readonly) olarak tutuluyor. Formlar ve grafikler
    /// renk kodu yazmak yerine Tema.Vurgu, Tema.Hardal gibi adları kullanıyor.
    /// Renk değiştirmek istersek sadece bu dosyayı değiştiriyoruz.
    ///
    /// DevExpress'in WXI teması "SVG paleti" ile boyanır: düğme, sekme, seçili satır,
    /// başlık çubuğu gibi her şey palet renklerinden çizilir. Uygula() metodu WXI'nin
    /// paletindeki renkleri bizim renklerimizle değiştirir; böylece BÜTÜN ekranlar
    /// tek seferde taslaktaki görünüme döner.
    /// </summary>
    public static class Tema
    {
        // ---------------- Taslaktaki renkler ----------------
        public static readonly Color Vurgu = Color.FromArgb(0x1F, 0x5C, 0x5A);        // koyu yeşil (ana renk)
        public static readonly Color VurguKoyu = Color.FromArgb(0x14, 0x3E, 0x3D);
        public static readonly Color VurguAcik = Color.FromArgb(0xE3, 0xEE, 0xED);     // seçili satır zemini
        public static readonly Color Zemin = Color.FromArgb(0xF6, 0xF4, 0xEF);         // bej zemin
        public static readonly Color ZeminKoyu = Color.FromArgb(0xEF, 0xEC, 0xE5);
        public static readonly Color Kart = Color.White;
        public static readonly Color Cerceve = Color.FromArgb(0xE2, 0xDE, 0xD5);
        public static readonly Color Metin = Color.FromArgb(0x1C, 0x1B, 0x19);
        public static readonly Color IkincilMetin = Color.FromArgb(0x5E, 0x5A, 0x52);
        public static readonly Color Hardal = Color.FromArgb(0xB7, 0x79, 0x1F);        // "dolmak üzere"
        public static readonly Color Kiremit = Color.FromArgb(0xA3, 0x46, 0x1F);       // "dolu" / uyarı
        public static readonly Color Baslik = Color.FromArgb(0x1C, 0x1B, 0x19);        // pencere başlık çubuğu

        /// <summary>Grafiklerde sırayla kullanılacak renkler (halka grafik dilimleri vb.).</summary>
        public static readonly Color[] GrafikRenkleri = { Vurgu, Hardal, Kiremit, Color.FromArgb(0x6B, 0x8F, 0x71), IkincilMetin };

        /// <summary>
        /// Taslaktaki tablo görünümü: ferah satırlar, dikey çizgi yok, başlıklar gri ve yarı kalın.
        /// Bütün ekranlardaki tablolar (liste ekranları, gişe, raporlar...) bu tek metodu çağırır.
        /// </summary>
        public static void TabloStili(GridView gorunum)
        {
            gorunum.RowHeight = 34;
            gorunum.ColumnPanelRowHeight = 36;
            gorunum.OptionsView.ShowVerticalLines = DevExpress.Utils.DefaultBoolean.False;
            gorunum.OptionsView.ShowIndicator = false;
            gorunum.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            gorunum.Appearance.HeaderPanel.ForeColor = IkincilMetin;
            gorunum.Appearance.FocusedRow.BackColor = VurguAcik;
            gorunum.Appearance.FocusedRow.ForeColor = Metin;
            gorunum.Appearance.HideSelectionRow.BackColor = VurguAcik;
            gorunum.Appearance.HideSelectionRow.ForeColor = Metin;
        }

        /// <summary>Program.cs'de, ilk form açılmadan önce bir kez çağrılır.</summary>
        public static void Uygula()
        {
            // Bütün DevExpress kontrollerinin varsayılan yazısı (taslaktaki gibi biraz daha büyük ve okunaklı).
            // İlk kontrol oluşturulmadan önce ayarlanmalı.
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 10F);

            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

            // Temanın o an etkin paleti; adı yoksa (WXI'da varsayılan durum) temanın varsayılan paleti.
            Skin skin = CommonSkins.GetSkin(UserLookAndFeel.Default);
            string aktifPalet = UserLookAndFeel.Default.ActiveSvgPaletteName;
            SvgPalette? palet = (string.IsNullOrEmpty(aktifPalet) ? null : skin.SvgPalettes[aktifPalet] as SvgPalette)
                                ?? skin.SvgPalettes[Skin.DefaultSkinPaletteName] as SvgPalette;
            if (palet == null)
                return;     // palet bulunamazsa WXI'nin kendi renkleri kalır, uygulama yine çalışır

            // Paletteki adlandırılmış renkleri değiştir. Temada olmayan bir ad varsa atlanır.
            // (Adlar WXI temasının kendi palet adları; uygulamadan okunarak bulundu.)
            void Ayarla(string ad, Color renk)
            {
                SvgColor? svgRenk = palet.Colors.FirstOrDefault(c => c.Name == ad);
                if (svgRenk != null)
                    svgRenk.Value = renk;
            }

            // Vurgu (seçili öğe, odak, başlık çubuğu, ilerleme çubuğu): mavi -> koyu yeşil
            foreach (string grup in new[] { "Primary", "Secondary" })
            {
                Ayarla($"{grup} Background 100", VurguAcik);
                Ayarla($"{grup} Background 0", Vurgu);
                Ayarla($"{grup} Background -100", Color.FromArgb(0x1A, 0x4F, 0x4D));
                Ayarla($"{grup} Background -200", VurguKoyu);
                Ayarla($"{grup} Foreground 100", Color.White);
                Ayarla($"{grup} Foreground 25", Color.FromArgb(0x7F, 0xA9, 0xA7));
            }

            // Zeminler: gri -> bej
            Ayarla("Background 200", Kart);
            Ayarla("Background 100", Color.FromArgb(0xFA, 0xF9, 0xF6));
            Ayarla("Background 0", Zemin);
            Ayarla("Background -100", ZeminKoyu);
            Ayarla("Background -200", Color.FromArgb(0xE9, 0xE6, 0xDF));

            // Yazılar
            Ayarla("Foreground 100", Metin);
            Ayarla("Foreground 50", Color.FromArgb(0x8A, 0x85, 0x7B));
            Ayarla("Edit Foreground 100", Metin);
            Ayarla("Edit Foreground 50", IkincilMetin);

            // Metin kutularının üzerine gelme / seçili hali: açık mavi -> açık yeşil
            Ayarla("Edit Background -100", Color.FromArgb(0xEE, 0xF5, 0xF4));
            Ayarla("Edit Background -200", VurguAcik);

            // Çizgiler ve çerçeveler: gri -> sıcak gri
            Ayarla("Line 100", Color.FromArgb(0xA9, 0xA4, 0x9A));
            Ayarla("Line 50", Color.FromArgb(0xD6, 0xD1, 0xC7));
            Ayarla("Line 25", Cerceve);

            // Değişikliği bütün kontrollere duyur
            LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
        }
    }
}
