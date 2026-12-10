using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Temel
{
    /// <summary>
    /// TÜM EKLEME / DÜZENLEME PENCERELERİNİN ATASI - SOYUT GENERIC FORM
    ///
    /// Ortak davranış:
    ///   - Alanlar LayoutControl içinde alt alta, etiketleri hizalı dizilir
    ///   - Alt kısımda "Kaydet" ve "Vazgeç"
    ///   - Kaydet: form alanlarını nesneye yaz -> Id 0 ise Ekle, değilse Guncelle
    ///   - Kural hatası olursa (DogrulamaException vb.) pencere KAPANMAZ, mesaj gösterilir;
    ///     kullanıcı yazdıklarını kaybetmeden düzeltebilir.
    ///
    /// Alt sınıflar sadece üç şeyi söyler:
    ///   AlanlariOlustur() : hangi kutular var
    ///   FormaYaz(kayit)   : nesnedeki değerleri kutulara koy
    ///   FormdanOku(kayit) : kutulardaki değerleri nesneye aktar
    /// </summary>
    public abstract class DuzenlemeFormuBase<T> : XtraForm where T : BaseEntity
    {
        protected readonly T Kayit;
        private readonly BaseServis<T> _servis;

        protected readonly LayoutControl yerlesim = new LayoutControl();
        private readonly SimpleButton btnKaydet = new SimpleButton();
        private readonly SimpleButton btnVazgec = new SimpleButton();

        protected abstract void AlanlariOlustur();
        protected abstract void FormaYaz(T kayit);
        protected abstract void FormdanOku(T kayit);

        /// <summary>
        /// Kayıt veritabanına yazıldıktan SONRA yapılacak ek iş (isteğe bağlı, "virtual").
        /// Örnek: Sergi kaydedilince, işaretlenen eserler çoka-çok ara tablosuna yazılır.
        /// Yeni kayıtta bu noktada Id artık doludur.
        /// </summary>
        protected virtual void KayittanSonra(T kayit)
        {
        }

        /// <param name="kayitAdi">Başlıkta görünecek ad, ör. "Merkez" -> "Yeni Merkez" / "Merkez Düzenle"</param>
        protected DuzenlemeFormuBase(T kayit, BaseServis<T> servis, string kayitAdi, Size boyut)
        {
            Kayit = kayit;
            _servis = servis;

            Text = kayit.Id == 0 ? $"Yeni {kayitAdi}" : $"{kayitAdi} Düzenle";
            // Pencere ekrandan uzun olmasın: alttaki Kaydet/Vazgeç her zaman görünsün.
            // Alanlar sığmazsa LayoutControl kendiliğinden kaydırma çubuğu gösterir.
            int ekranYuksekligi = Screen.PrimaryScreen?.WorkingArea.Height ?? boyut.Height;
            ClientSize = new Size(boyut.Width, Math.Min(boyut.Height, ekranYuksekligi - 60));
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;

            yerlesim.Dock = DockStyle.Fill;

            var altPanel = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };

            btnVazgec.Text = "Vazgeç";
            btnVazgec.Size = new Size(110, 34);
            btnVazgec.Top = 10;
            btnVazgec.DialogResult = DialogResult.Cancel;

            btnKaydet.Text = "Kaydet";
            btnKaydet.Size = new Size(110, 34);
            btnKaydet.Top = 10;
            btnKaydet.ImageOptions.ImageUri.Uri = "Save";
            btnKaydet.Click += (gonderen, e) => Kaydet();

            altPanel.Controls.Add(btnVazgec);
            altPanel.Controls.Add(btnKaydet);

            // Düğmeleri panelin o anki genişliğine göre sağa yasla.
            // (Sabit koordinat + Anchor, ekran ölçeklendirmesinde (%125, %150) düğmeleri pencere dışına itebiliyordu.)
            altPanel.Resize += (gonderen, e) =>
            {
                btnKaydet.Left = altPanel.ClientSize.Width - btnKaydet.Width - 18;
                btnVazgec.Left = btnKaydet.Left - btnVazgec.Width - 12;
            };

            Controls.Add(yerlesim);
            Controls.Add(altPanel);

            AcceptButton = btnKaydet;
            CancelButton = btnVazgec;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            yerlesim.BeginUpdate();
            AlanlariOlustur();
            yerlesim.EndUpdate();
            FormaYaz(Kayit);
        }

        /// <summary>
        /// Yerleşime etiketli bir alan ekler. Çok satırlı kutular (açıklama, biyografi) için yükseklik verilebilir.
        /// </summary>
        protected void Alan(string etiket, Control kontrol, int yukseklik = 0)
        {
            LayoutControlItem oge = yerlesim.Root.AddItem(etiket, kontrol);
            if (yukseklik > 0)
            {
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(100, yukseklik);
                oge.MaxSize = new Size(0, yukseklik);
            }
        }

        private void Kaydet()
        {
            try
            {
                FormdanOku(Kayit);

                if (Kayit.Id == 0)
                    _servis.Ekle(Kayit);
                else
                    _servis.Guncelle(Kayit);

                KayittanSonra(Kayit);

                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                // Pencere açık kalır; kullanıcı hatalı alanı düzeltip tekrar Kaydet'e basabilir.
                Mesaj.HataGoster(ex);
            }
        }

        // ---------------- Alt sınıflar için küçük yardımcılar ----------------

        /// <summary>Boş bırakılabilen sayı kutusundan (SpinEdit) int? okur.</summary>
        protected static int? BosOlabilenSayi(SpinEdit kutu)
            => kutu.EditValue is null or DBNull ? null : Convert.ToInt32(kutu.EditValue);

        /// <summary>Boş bırakılabilen yıl kutusu oluşturur (ör. doğum yılı).</summary>
        protected static SpinEdit YilKutusu()
        {
            var kutu = new SpinEdit();
            kutu.Properties.IsFloatValue = false;
            kutu.Properties.MinValue = 0;
            kutu.Properties.MaxValue = 2100;
            kutu.Properties.AllowNullInput = DevExpress.Utils.DefaultBoolean.True;
            // "0" biçimi: binlik ayırıcı yok (1.865 değil 1865 görünsün)
            kutu.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            kutu.Properties.DisplayFormat.FormatString = "0";
            kutu.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            kutu.Properties.EditFormat.FormatString = "0";
            kutu.EditValue = null;
            return kutu;
        }
    }
}
