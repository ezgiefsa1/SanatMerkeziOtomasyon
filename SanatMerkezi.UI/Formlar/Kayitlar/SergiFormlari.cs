using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.UI.Temel;

namespace SanatMerkezi.UI.Formlar.Kayitlar
{
    /// <summary>SERGİLER LİSTESİ</summary>
    public class SergiListeForm : ListeFormuBase<Sergi>
    {
        private readonly SergiServisi _servis = new SergiServisi();

        public SergiListeForm()
        {
            Text = "Sergiler";
        }

        protected override BaseServis<Sergi> Servis => _servis;

        protected override void SutunlariOlustur()
        {
            gorunum.Columns.AddVisible(nameof(Sergi.Ad), "Sergi Adı");
            gorunum.Columns.AddVisible("Merkez.Ad", "Merkez");
            gorunum.Columns.AddVisible(nameof(Sergi.TarihAraligi), "Tarihler");
            gorunum.Columns.AddVisible(nameof(Sergi.AktifMi), "Açık mı?");     // bool -> onay kutusu olarak görünür
        }

        protected override Sergi YeniKayit() => new Sergi();

        protected override XtraForm DuzenlemeFormu(Sergi kayit) => new SergiDuzenleForm(kayit, _servis);
    }

    /// <summary>
    /// SERGİ EKLEME / DÜZENLEME PENCERESİ
    ///
    /// ÇOKA-ÇOK İLİŞKİNİN ARAYÜZDEKİ KARŞILIĞI:
    /// Alttaki listede koleksiyondaki tüm eserler var; sergide olanlar işaretli gelir.
    /// Kaydet'e basınca önce sergi kaydedilir (Ekle/Guncelle), sonra KayittanSonra() içinde
    /// işaretli eserler SergiServisi.EserleriAyarla() ile "SergiEserleri" ara tablosuna yazılır.
    /// </summary>
    public class SergiDuzenleForm : DuzenlemeFormuBase<Sergi>
    {
        private readonly SergiServisi _sergiServisi;

        private readonly TextEdit txtAd = new TextEdit();
        private readonly LookUpEdit lkpMerkez = new LookUpEdit();
        private readonly DateEdit dtBaslangic = new DateEdit();
        private readonly CheckEdit chkKalici = new CheckEdit();
        private readonly DateEdit dtBitis = new DateEdit();
        private readonly MemoEdit txtAciklama = new MemoEdit();
        private readonly CheckedListBoxControl lstEserler = new CheckedListBoxControl();

        public SergiDuzenleForm(Sergi kayit, SergiServisi servis)
            : base(kayit, servis, "Sergi", new Size(620, 700))
        {
            _sergiServisi = servis;
        }

        protected override void AlanlariOlustur()
        {
            lkpMerkez.Properties.DataSource = new MerkezServisi().Listele();
            lkpMerkez.Properties.DisplayMember = "Ad";
            lkpMerkez.Properties.ValueMember = "Id";
            lkpMerkez.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Merkez"));
            lkpMerkez.Properties.NullText = "Merkez seçin";

            chkKalici.Text = "Kalıcı sergi (bitiş tarihi yok)";
            chkKalici.CheckedChanged += (gonderen, e) => dtBitis.Enabled = !chkKalici.Checked;

            // Koleksiyondaki tüm eserler; bu sergide olanlar işaretli
            List<int> sergidekiler = Kayit.Id == 0 ? new List<int>() : _sergiServisi.EserIdleriniGetir(Kayit.Id);
            foreach (Eser eser in new EserServisi().Listele().OrderBy(e => e.Ad))
            {
                var durum = sergidekiler.Contains(eser.Id) ? CheckState.Checked : CheckState.Unchecked;
                lstEserler.Items.Add(new CheckedListBoxItem(eser.Id, $"{eser.Ad} — {eser.Sanatci?.AdSoyad}", durum));
            }

            Alan("Sergi adı", txtAd);
            Alan("Merkez", lkpMerkez);
            Alan("Başlangıç tarihi", dtBaslangic);
            Alan(" ", chkKalici);
            Alan("Bitiş tarihi", dtBitis);
            Alan("Açıklama", txtAciklama, 90);
            Alan("Sergideki eserler", lstEserler, 230);
        }

        protected override void FormaYaz(Sergi kayit)
        {
            txtAd.Text = kayit.Ad;
            lkpMerkez.EditValue = kayit.MerkezId == 0 ? null : kayit.MerkezId;
            dtBaslangic.DateTime = kayit.BaslangicTarihi;
            chkKalici.Checked = kayit.KaliciMi;
            dtBitis.EditValue = kayit.BitisTarihi;
            dtBitis.Enabled = !kayit.KaliciMi;
            txtAciklama.Text = kayit.Aciklama;
        }

        protected override void FormdanOku(Sergi kayit)
        {
            kayit.Ad = txtAd.Text.Trim();
            kayit.MerkezId = lkpMerkez.EditValue is int merkezId ? merkezId : 0;
            kayit.BaslangicTarihi = dtBaslangic.DateTime.Date;
            kayit.BitisTarihi = chkKalici.Checked || dtBitis.EditValue == null
                ? null
                : dtBitis.DateTime.Date;
            kayit.Aciklama = txtAciklama.Text.Trim();
        }

        /// <summary>Sergi kaydedildikten sonra işaretli eserleri ara tabloya yaz.</summary>
        protected override void KayittanSonra(Sergi kayit)
        {
            List<int> isaretliler = lstEserler.Items
                .Cast<CheckedListBoxItem>()
                .Where(oge => oge.CheckState == CheckState.Checked)
                .Select(oge => (int)oge.Value)
                .ToList();

            _sergiServisi.EserleriAyarla(kayit.Id, isaretliler);
        }
    }
}
