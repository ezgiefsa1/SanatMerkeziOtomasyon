using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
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

            int x = 12;
            Dugme("Yeni", "Add", Yeni, ref x);
            Dugme("Düzenle", "Edit", Duzenle, ref x);
            Dugme("Sil", "Delete", Sil, ref x);
            Dugme("Yenile", "Refresh", Listele, ref x);
            Dugme("Excel'e Aktar", "ExportToXLSX", ExceleAktar, ref x);

            // Tablo
            tablo.Dock = DockStyle.Fill;
            tablo.MainView = gorunum;
            tablo.ViewCollection.Add(gorunum);
            gorunum.GridControl = tablo;

            gorunum.OptionsBehavior.Editable = false;               // tabloda doğrudan değişiklik yok, form ile
            gorunum.OptionsBehavior.AutoPopulateColumns = false;    // sütunları biz seçiyoruz
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsView.ShowAutoFilterRow = true;           // her sütunun altında filtre satırı
            gorunum.OptionsFind.AlwaysVisible = true;               // üstte arama kutusu
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            gorunum.DoubleClick += (gonderen, e) => Duzenle();      // satıra çift tıklayınca düzenle

            Controls.Add(tablo);
            Controls.Add(dugmePaneli);
        }

        private void Dugme(string baslik, string simge, Action tiklaninca, ref int x)
        {
            var dugme = new SimpleButton
            {
                Text = baslik,
                Location = new Point(x, 10),
                Size = new Size(baslik.Length > 8 ? 130 : 100, 32)
            };
            dugme.ImageOptions.ImageUri.Uri = simge;
            dugme.Click += (gonderen, e) => tiklaninca();
            dugmePaneli.Controls.Add(dugme);
            x += dugme.Width + 8;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            SutunlariOlustur();
            Listele();
        }

        /// <summary>Tabloyu veritabanından yeniden doldurur.</summary>
        protected void Listele()
        {
            try
            {
                tablo.DataSource = Servis.Listele();
                gorunum.BestFitColumns();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }

        /// <summary>Tabloda seçili satırdaki kayıt (yoksa null).</summary>
        protected T? SeciliKayit => gorunum.GetFocusedRow() as T;

        private void Yeni()
        {
            using XtraForm form = DuzenlemeFormu(YeniKayit());
            if (form.ShowDialog(this) == DialogResult.OK)
                Listele();
        }

        private void Duzenle()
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

        private void ExceleAktar()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Excel dosyası (*.xlsx)|*.xlsx",
                FileName = $"{Text} {DateTime.Now:yyyy-MM-dd}.xlsx"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                tablo.ExportToXlsx(dialog.FileName);     // DevExpress: tabloyu görüldüğü gibi Excel'e aktarır
                Mesaj.Bilgi($"Liste Excel dosyasına aktarıldı:\n{dialog.FileName}");
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }
        }
    }
}
