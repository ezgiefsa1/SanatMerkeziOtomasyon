using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Temel;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Temel
{
    /// <summary>
    /// TÜM LİSTE EKRANLARININ ATASI - SOYUT GENERIC FORM
    ///
    /// Merkezler, Sanatçılar, Eserler, Sergiler... Hepsinin listeleme ekranı aynı işi yapar:
    ///   üstte düğmeler (Yeni, Düzenle, Sil, Yenile, Excel'e Aktar), altında bir tablo (GridControl).
    /// Bu ortak davranış BİR KEZ burada yazıldı. Her ekran bu sınıftan türeyip sadece
    /// kendine özgü olanları söyler:
    ///   - Hangi servis?               (Servis)
    ///   - Hangi sütunlar?             (SutunlariOlustur)
    ///   - Boş kayıt nasıl oluşturulur? (YeniKayit)
    ///   - Hangi düzenleme formu?      (DuzenlemeFormu)
    ///
    /// Bu, Business katmanındaki BaseServis&lt;T&gt; ile aynı fikir: ŞABLON METOT deseni.
    /// Adımlar (Yeni'ye basınca: boş kayıt oluştur -> formu aç -> kaydedildiyse listeyi yenile)
    /// burada sabit, ayrıntılar alt sınıflarda.
    ///
    /// GENERIC KISIT: "where T : BaseEntity" -> her kaydın Id'si olduğunu bildiğimiz için
    /// seçili satırın Id'siyle Getir/Sil çağırabiliyoruz.
    /// </summary>
    public abstract class ListeFormuBase<T> : XtraForm where T : BaseEntity
    {
        protected readonly GridControl tablo = new GridControl();
        protected readonly GridView gorunum = new GridView();
        protected readonly PanelControl dugmePaneli = new PanelControl();
        protected readonly Panel baslikPaneli = new Panel();
        private readonly Label lblBaslik = new Label();
        private readonly Label lblKayitSayisi = new Label();
        private int _dugmeX = 12;     // bir sonraki düğmenin soldan konumu

        // ---------------- ALT SINIFLARIN DOLDURACAĞI KISIMLAR ----------------

        /// <summary>Bu ekranın kullandığı servis (MerkezServisi, SanatciServisi...).</summary>
        protected abstract BaseServis<T> Servis { get; }

        /// <summary>Tablonun sütunları. Örn: gorunum.Columns.AddVisible("Ad", "Merkez Adı")</summary>
        protected abstract void SutunlariOlustur();

        /// <summary>"Yeni" düğmesine basınca forma gönderilecek boş kayıt.</summary>
        protected abstract T YeniKayit();

        /// <summary>Kaydı düzenleyecek form (yeni kayıt için de aynı form kullanılır).</summary>
        protected abstract XtraForm DuzenlemeFormu(T kayit);

        // ---------------- ORTAK KISIM ----------------

        protected ListeFormuBase()
        {
            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            // Üstteki düğme çubuğu
            dugmePaneli.Dock = DockStyle.Top;
            dugmePaneli.Height = 52;
            dugmePaneli.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;

            Dugme("Yeni", "Add", Yeni);
            Dugme("Düzenle", "Edit", Duzenle);
            Dugme("Sil", "Delete", Sil);
            Dugme("Yenile", "Refresh", Listele);
            Dugme("Excel'e Aktar", "ExportToXLSX", () => DisariAktar(DisaAktarma.Excel));
            Dugme("PDF'e Aktar", "ExportToPDF", () => DisariAktar(DisaAktarma.Pdf));

            // Tablo
            tablo.Dock = DockStyle.Fill;
            tablo.MainView = gorunum;
            tablo.ViewCollection.Add(gorunum);
            gorunum.GridControl = tablo;

            gorunum.OptionsBehavior.Editable = false;               // tabloda doğrudan değişiklik yok, form ile
            gorunum.OptionsBehavior.AutoPopulateColumns = false;    // sütunları biz seçiyoruz
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsDetail.EnableMasterViewMode = false;     // ilişkili listeler (ör. Biletler) "+" ile açılan alt tablo olmasın
            gorunum.OptionsView.ShowAutoFilterRow = true;           // her sütunun altında filtre satırı
            gorunum.OptionsFind.AlwaysVisible = true;               // üstte arama kutusu
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            gorunum.DoubleClick += (gonderen, e) => Duzenle();      // satıra çift tıklayınca düzenle
            Tema.TabloStili(gorunum);

            // Ekran başlığı (taslaktaki gibi): büyük başlık ve altında kayıt sayısı
            baslikPaneli.Dock = DockStyle.Top;
            baslikPaneli.Height = 74;
            baslikPaneli.BackColor = Tema.Zemin;
            lblBaslik.AutoSize = true;
            lblBaslik.Location = new Point(14, 8);
            lblBaslik.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblBaslik.ForeColor = Tema.Metin;
            lblKayitSayisi.AutoSize = true;
            lblKayitSayisi.Location = new Point(17, 44);
            lblKayitSayisi.Font = new Font("Segoe UI", 10F);
            lblKayitSayisi.ForeColor = Tema.IkincilMetin;
            baslikPaneli.Controls.AddRange(new Control[] { lblBaslik, lblKayitSayisi });
            TextChanged += (gonderen, e) => lblBaslik.Text = Text;    // başlık = formun adı (Merkezler, Sanatçılar...)

            // Yerleşim: düğmeler en üstte, altında başlık, kalan alan tablo (sondan eklenen önce yerleşir)
            Controls.Add(tablo);
            Controls.Add(baslikPaneli);
            Controls.Add(dugmePaneli);
        }

        /// <summary>
        /// Düğme çubuğuna bir düğme ekler. protected: alt sınıflar kendi düğmelerini de ekleyebilir
        /// (ör. Eserler ekranındaki "Kart Görünümü" / "Liste Görünümü").
        /// </summary>
        protected void Dugme(string baslik, string simge, Action tiklaninca)
        {
            var dugme = new SimpleButton
            {
                Text = baslik,
                Location = new Point(_dugmeX, 10),
                Size = new Size(baslik.Length > 8 ? 140 : 100, 32)
            };
            dugme.ImageOptions.ImageUri.Uri = simge + ";Size16x16";   // küçük (16 piksel) simge
            dugme.Click += (gonderen, e) => tiklaninca();
            dugmePaneli.Controls.Add(dugme);
            _dugmeX += dugme.Width + 8;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            SutunlariOlustur();
            Listele();
        }

        /// <summary>
        /// Tabloda gösterilecek kayıtlar. Varsayılan: servisin Listele() metodu.
        /// virtual: bir ekran farklı bir sorgu ya da filtre kullanmak isterse ezebilir
        /// (ör. Eserler ekranı sergi ve merkez bilgisini de getirip filtreliyor).
        /// </summary>
        protected virtual IEnumerable<T> VeriGetir() => Servis.Listele();

        /// <summary>Tabloyu veritabanından yeniden doldurur.</summary>
        protected void Listele()
        {
            try
            {
                List<T> kayitlar = VeriGetir().ToList();
                tablo.DataSource = kayitlar;
                lblKayitSayisi.Text = $"{kayitlar.Count} kayıt";
                gorunum.BestFitColumns();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>
        /// Seçili kayıt (yoksa null). Tablo hangi görünümdeyse (satırlar ya da kartlar) ondan okunur:
        /// GridView ve TileView'in ortak atası ColumnView olduğu için ikisinde de aynı kod çalışır (çok biçimlilik).
        /// </summary>
        protected T? SeciliKayit => (tablo.MainView as ColumnView)?.GetFocusedRow() as T;

        private void Yeni()
        {
            using XtraForm form = DuzenlemeFormu(YeniKayit());
            if (form.ShowDialog(this) == DialogResult.OK)
                Listele();
        }

        protected void Duzenle()
        {
            T? secili = SeciliKayit;
            if (secili == null)
            {
                Mesaj.Uyari("Düzenlemek için listeden bir kayıt seçin.");
                return;
            }

            try
            {
                // Listedeki nesne yerine veritabanından güncel halini alıyoruz.
                T guncel = Servis.Getir(secili.Id);
                using XtraForm form = DuzenlemeFormu(guncel);
                if (form.ShowDialog(this) == DialogResult.OK)
                    Listele();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        private void Sil()
        {
            T? secili = SeciliKayit;
            if (secili == null)
            {
                Mesaj.Uyari("Silmek için listeden bir kayıt seçin.");
                return;
            }

            if (!Mesaj.Onay($"\"{secili}\" kaydı silinecek. Emin misiniz?", "Silme Onayı"))
                return;

            try
            {
                Servis.Sil(secili.Id);
                Listele();
            }
            catch (Exception ex)
            {
                // Bağlı kaydı varsa IliskiliKayitException -> "Bu merkeze bağlı sergi veya etkinlikler var..."
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>
        /// Kart görünümündeyken (ör. Eserler) aktarma tablo görünümünden yapılır; sonra eski görünüme dönülür.
        /// Asıl aktarma işi Yardimcilar/DisaAktarma sınıfında (Satış Raporu ekranı da onu kullanıyor).
        /// </summary>
        private void DisariAktar(Action<GridControl, IWin32Window, string> aktar)
        {
            var oncekiGorunum = tablo.MainView;
            try
            {
                tablo.MainView = gorunum;
                aktar(tablo, this, Text);
            }
            finally
            {
                tablo.MainView = oncekiGorunum;
            }
        }
    }
}
