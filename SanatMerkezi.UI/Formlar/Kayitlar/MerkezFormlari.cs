using DevExpress.XtraEditors;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.UI.Temel;

namespace SanatMerkezi.UI.Formlar.Kayitlar
{
    /// <summary>
    /// MERKEZLER LİSTESİ
    /// ListeFormuBase&lt;Merkez&gt;'ten türediği için Yeni/Düzenle/Sil/Yenile/Excel düğmeleri,
    /// arama kutusu ve filtre satırı hazır geliyor. Burada sadece merkeze özgü olanlar var.
    /// </summary>
    public class MerkezListeForm : ListeFormuBase<Merkez>
    {
        private readonly MerkezServisi _servis = new MerkezServisi();

        public MerkezListeForm()
        {
            Text = "Merkezler";
        }

        protected override BaseServis<Merkez> Servis => _servis;

        protected override void SutunlariOlustur()
        {
            gorunum.Columns.AddVisible(nameof(Merkez.Ad), "Merkez Adı");
            gorunum.Columns.AddVisible(nameof(Merkez.Adres), "Adres");
            gorunum.Columns.AddVisible(nameof(Merkez.CalismaSaatleri), "Çalışma Saatleri");
            gorunum.Columns.AddVisible(nameof(Merkez.Telefon), "Telefon");
        }

        protected override Merkez YeniKayit() => new Merkez();

        protected override XtraForm DuzenlemeFormu(Merkez kayit) => new MerkezDuzenleForm(kayit, _servis);
    }

    /// <summary>MERKEZ EKLEME / DÜZENLEME PENCERESİ</summary>
    public class MerkezDuzenleForm : DuzenlemeFormuBase<Merkez>
    {
        private readonly TextEdit txtAd = new TextEdit();
        private readonly MemoEdit txtAdres = new MemoEdit();
        private readonly TextEdit txtTelefon = new TextEdit();
        private readonly TextEdit txtCalismaSaatleri = new TextEdit();

        public MerkezDuzenleForm(Merkez kayit, MerkezServisi servis)
            : base(kayit, servis, "Merkez", new Size(520, 330))
        {
        }

        protected override void AlanlariOlustur()
        {
            Alan("Merkez adı", txtAd);
            Alan("Adres", txtAdres, 70);
            Alan("Telefon", txtTelefon);
            Alan("Çalışma saatleri", txtCalismaSaatleri);
            txtCalismaSaatleri.Properties.NullValuePrompt = "ör. Pazartesi hariç her gün 10:00-18:00";
        }

        protected override void FormaYaz(Merkez kayit)
        {
            txtAd.Text = kayit.Ad;
            txtAdres.Text = kayit.Adres;
            txtTelefon.Text = kayit.Telefon;
            txtCalismaSaatleri.Text = kayit.CalismaSaatleri;
        }

        protected override void FormdanOku(Merkez kayit)
        {
            kayit.Ad = txtAd.Text.Trim();
            kayit.Adres = txtAdres.Text.Trim();
            kayit.Telefon = txtTelefon.Text.Trim();
            kayit.CalismaSaatleri = txtCalismaSaatleri.Text.Trim();
        }
    }
}
