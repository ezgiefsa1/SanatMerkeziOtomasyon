using DevExpress.XtraEditors;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar
{
    /// <summary>
    /// GİRİŞ FORMU
    ///
    /// XtraForm: DevExpress'in Form sınıfı (temaya uyumlu). Bu formu KALITIM ile ondan türetiyoruz.
    /// Kontroller tasarımcı (designer) yerine kodla oluşturuldu: böylece her satırın ne yaptığı
    /// açıkça görülüyor. Visual Studio'da çift tıklayınca tasarımcı açılırsa F7 ile koda geçin.
    ///
    /// KAPSÜLLEME: Kontroller "private": formun dışından kimse metin kutularına erişemez.
    /// Form sadece sonucunu (DialogResult.OK) dışarı bildirir.
    /// </summary>
    public class GirisForm : XtraForm
    {
        private readonly TextEdit txtKullaniciAdi = new TextEdit();
        private readonly TextEdit txtSifre = new TextEdit();
        private readonly SimpleButton btnGiris = new SimpleButton();
        private readonly SimpleButton btnCikis = new SimpleButton();

        private readonly GirisServisi _girisServisi = new GirisServisi();

        public GirisForm()
        {
            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            Text = "Sanat Merkezi Otomasyonu - Giriş";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(420, 310);

            var lblBaslik = new LabelControl { Text = "Sanat Merkezi Otomasyonu", Location = new Point(40, 28) };
            lblBaslik.Appearance.Font = new Font("Segoe UI", 16F, FontStyle.Bold);

            var lblAciklama = new LabelControl { Text = "Devam etmek için giriş yapın.", Location = new Point(40, 70) };

            var lblKullanici = new LabelControl { Text = "Kullanıcı adı", Location = new Point(40, 110) };
            txtKullaniciAdi.Location = new Point(40, 130);
            txtKullaniciAdi.Size = new Size(340, 28);

            var lblSifre = new LabelControl { Text = "Şifre", Location = new Point(40, 172) };
            txtSifre.Location = new Point(40, 192);
            txtSifre.Size = new Size(340, 28);
            txtSifre.Properties.UseSystemPasswordChar = true;     // yazılanlar ••• olarak görünür

            btnCikis.Text = "Çıkış";
            btnCikis.Location = new Point(40, 250);
            btnCikis.Size = new Size(110, 36);
            btnCikis.DialogResult = DialogResult.Cancel;

            btnGiris.Text = "Giriş Yap";
            btnGiris.Location = new Point(230, 250);
            btnGiris.Size = new Size(150, 36);
            btnGiris.Click += BtnGiris_Click;

            AcceptButton = btnGiris;    // Enter tuşu = Giriş Yap
            CancelButton = btnCikis;    // Esc tuşu   = Çıkış

            Controls.AddRange(new Control[]
            {
                lblBaslik, lblAciklama, lblKullanici, txtKullaniciAdi, lblSifre, txtSifre, btnCikis, btnGiris
            });
        }

        private void BtnGiris_Click(object? sender, EventArgs e)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                _girisServisi.GirisYap(txtKullaniciAdi.Text, txtSifre.Text);

                DialogResult = DialogResult.OK;     // Program.cs bunu görünce ana formu açar
                Close();
            }
            catch (Exception ex)
            {
                // GirisBasarisizException -> "Kullanıcı adı veya şifre hatalı." (Mesaj.HataGoster türüne göre gösterir)
                Mesaj.HataGoster(ex);
                txtSifre.Text = string.Empty;
                txtSifre.Focus();
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }
    }
}
