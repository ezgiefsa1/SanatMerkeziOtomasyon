using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using DevExpress.XtraEditors;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar.Asistan
{
    /// <summary>
    /// AI Asistan ekranının küçük, kendi çizdiğimiz kontrolleri:
    ///   - Cip          : yuvarlak köşeli öneri düğmesi ("Bu ay biten sergiler") ya da filtre etiketi ("Merkez = Kordon")
    ///   - SohbetBalonu : bir sohbet mesajı (kullanıcı sağda koyu, asistan solda açık yeşil)
    /// Hazır kontrollerde köşe yuvarlatma olmadığı için OnPaint'i ezip (override) GraphicsPath ile kendimiz çiziyoruz.
    /// </summary>
    internal static class Cizim
    {
        /// <summary>Her köşesi ayrı yarıçaplı yuvarlak dikdörtgen (balonun "kuyruk" köşesi 2 px olsun diye).</summary>
        public static GraphicsPath Yuvarlak(Rectangle r, int solUst, int sagUst, int sagAlt, int solAlt)
        {
            var yol = new GraphicsPath();
            Kose(yol, r.Left, r.Top, solUst, 180);
            Kose(yol, r.Right - sagUst * 2, r.Top, sagUst, 270);
            Kose(yol, r.Right - sagAlt * 2, r.Bottom - sagAlt * 2, sagAlt, 0);
            Kose(yol, r.Left, r.Bottom - solAlt * 2, solAlt, 90);
            yol.CloseFigure();
            return yol;
        }

        public static GraphicsPath Yuvarlak(Rectangle r, int yaricap) => Yuvarlak(r, yaricap, yaricap, yaricap, yaricap);

        // Köşedeki çeyrek daire (yay). Yarıçap en az 1 px: 0 olursa AddArc hata verir.
        private static void Kose(GraphicsPath yol, int x, int y, int yaricap, float baslangicAcisi)
            => yol.AddArc(x, y, Math.Max(1, yaricap) * 2, Math.Max(1, yaricap) * 2, baslangicAcisi, 90);

        /// <summary>
        /// Yapay zekanın kısa "markdown" yanıtını DevExpress etiketinin anladığı HTML'e çevirir:
        ///   **kalın**  ->  &lt;b&gt;kalın&lt;/b&gt;        "- madde"  ->  "•  madde"
        /// </summary>
        public static string Html(string metin)
        {
            // Etiket karakterlerini zararsız hale getir; yanıttaki "<" bir HTML etiketi sanılmasın
            string s = metin.Replace("\r", "").Replace("<", "‹").Replace(">", "›");
            s = Regex.Replace(s, @"\*\*(.+?)\*\*", "<b>$1</b>");
            s = Regex.Replace(s, @"(?m)^\s*[-*]\s+", "   •  ");
            s = Regex.Replace(s, @"\n{3,}", "\n\n");
            return s.Trim();
        }

        /// <summary>HTML etiketleri atılmış metnin en uzun satırının genişliği (balon genişliği için).</summary>
        public static int EnUzunSatir(string html, Font font)
        {
            string duz = Regex.Replace(html, "<.*?>", "");
            int enUzun = 0;
            foreach (string satir in duz.Split('\n'))
                enUzun = Math.Max(enUzun, TextRenderer.MeasureText(satir, font).Width);
            return (int)(enUzun * 1.06) + 6;   // kalın yazılar biraz daha geniş
        }
    }

    /// <summary>Yuvarlak "çip": tıklanabilir öneri düğmesi ya da sadece gösterilen filtre etiketi.</summary>
    internal class Cip : Control
    {
        private readonly bool _tiklanabilir;
        private bool _uzerinde;

        public Cip(string metin, bool tiklanabilir)
        {
            _tiklanabilir = tiklanabilir;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);

            Text = metin;
            Font = tiklanabilir ? new Font("Segoe UI", 9.5F) : new Font("Consolas", 9F, FontStyle.Bold);
            Cursor = tiklanabilir ? Cursors.Hand : Cursors.Default;
            Size yazi = TextRenderer.MeasureText(metin, Font);
            Size = tiklanabilir ? new Size(yazi.Width + 30, 38) : new Size(yazi.Width + 14, 24);
            Margin = tiklanabilir ? new Padding(0, 0, 8, 0) : new Padding(0, 0, 6, 6);
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _uzerinde = true; Invalidate(); }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _uzerinde = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Tema.Kart);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var alan = new Rectangle(0, 0, Width - 1, Height - 1);
            Color zemin = !_tiklanabilir ? Tema.VurguAcik
                        : !Enabled ? Tema.ZeminKoyu
                        : _uzerinde ? Tema.VurguAcik : Tema.Kart;
            Color yazi = !_tiklanabilir || _uzerinde ? Tema.Vurgu : Enabled ? Color.FromArgb(0x3A, 0x37, 0x30) : Tema.IkincilMetin;

            using GraphicsPath yol = Cizim.Yuvarlak(alan, _tiklanabilir ? Height / 2 - 1 : 4);
            using (var firca = new SolidBrush(zemin))
                g.FillPath(firca, yol);
            if (_tiklanabilir)
            {
                using var kalem = new Pen(_uzerinde ? Tema.Vurgu : Color.FromArgb(0xD6, 0xD1, 0xC6));
                g.DrawPath(kalem, yol);
            }

            TextRenderer.DrawText(g, Text, Font, alan, yazi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    /// <summary>
    /// Bir sohbet mesajı. Kullanıcının mesajı sağda koyu zeminli, asistanınki solda açık yeşil ve çerçeveli.
    /// Asistan bir etkinlik önerdiyse balonun altında "Gişede aç" düğmeleri çıkar.
    /// </summary>
    internal class SohbetBalonu : Panel
    {
        private static readonly Color AsistanZemini = Color.FromArgb(0xF2, 0xF8, 0xF7);
        private static readonly Color AsistanCercevesi = Color.FromArgb(0xCF, 0xE0, 0xDE);

        private readonly LabelControl _yazi = new LabelControl();
        private readonly FlowLayoutPanel? _dugmeler;
        private readonly string _html;

        public bool KullaniciMi { get; }

        public SohbetBalonu(bool kullaniciMi, string metin, IReadOnlyList<(string Baslik, Action Calistir)>? eylemler = null)
        {
            KullaniciMi = kullaniciMi;
            _html = kullaniciMi ? metin.Replace("<", "‹").Replace(">", "›") : Cizim.Html(metin);

            DoubleBuffered = true;
            BackColor = Tema.Kart;
            Padding = new Padding(16, 12, 16, 13);
            Color zemin = kullaniciMi ? Tema.Metin : AsistanZemini;

            _yazi.AllowHtmlString = true;
            _yazi.Text = _html;
            _yazi.AutoSizeMode = LabelAutoSizeMode.Vertical;
            _yazi.Appearance.Font = new Font("Segoe UI", 10.5F);
            _yazi.Appearance.ForeColor = kullaniciMi ? Color.White : Tema.Metin;
            _yazi.Appearance.BackColor = zemin;
            _yazi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _yazi.Location = new Point(Padding.Left, Padding.Top);
            Controls.Add(_yazi);

            if (eylemler is { Count: > 0 })
            {
                _dugmeler = new FlowLayoutPanel { AutoSize = true, BackColor = zemin, WrapContents = true, Margin = Padding.Empty };
                foreach ((string baslik, Action calistir) in eylemler)
                {
                    var dugme = new SimpleButton { Text = baslik, Height = 36, Margin = new Padding(0, 0, 8, 4) };
                    dugme.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                    dugme.Appearance.ForeColor = Color.White;
                    dugme.Appearance.BackColor = Tema.Vurgu;
                    dugme.Width = TextRenderer.MeasureText(baslik, dugme.Appearance.Font).Width + 34;
                    dugme.Click += (gonderen, e) => calistir();
                    _dugmeler.Controls.Add(dugme);
                }
                Controls.Add(_dugmeler);
            }
        }

        /// <summary>Balonu verilen en büyük genişliğe göre boyutlandırır (sohbet alanı her yeniden boyutlandığında).</summary>
        public void Yerlestir(int enFazlaGenislik)
        {
            int icGenislik = Math.Min(enFazlaGenislik - Padding.Horizontal,
                                      Cizim.EnUzunSatir(_html, _yazi.Appearance.Font));
            if (_dugmeler != null)
            {
                _dugmeler.MaximumSize = new Size(enFazlaGenislik - Padding.Horizontal, 0);
                icGenislik = Math.Max(icGenislik, Math.Min(_dugmeler.PreferredSize.Width, enFazlaGenislik - Padding.Horizontal));
            }
            icGenislik = Math.Max(icGenislik, 40);

            _yazi.Width = icGenislik;            // AutoSizeMode.Vertical: yükseklik metne göre kendiliğinden ayarlanır
            int alt = _yazi.Bottom;
            if (_dugmeler != null)
            {
                _dugmeler.Location = new Point(Padding.Left, alt + 12);
                alt = _dugmeler.Bottom;
            }
            Size = new Size(icGenislik + Padding.Horizontal, alt + Padding.Bottom);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var alan = new Rectangle(0, 0, Width - 1, Height - 1);

            // Taslaktaki gibi: kullanıcı balonunun sağ alt, asistanınkinin sol alt köşesi sivri
            using GraphicsPath yol = KullaniciMi ? Cizim.Yuvarlak(alan, 12, 12, 2, 12) : Cizim.Yuvarlak(alan, 12, 12, 12, 2);
            using (var firca = new SolidBrush(KullaniciMi ? Tema.Metin : AsistanZemini))
                g.FillPath(firca, yol);
            if (!KullaniciMi)
            {
                using var kalem = new Pen(AsistanCercevesi);
                g.DrawPath(kalem, yol);
            }
        }
    }
}
