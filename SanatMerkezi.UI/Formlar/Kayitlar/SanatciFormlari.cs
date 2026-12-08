using DevExpress.XtraEditors;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.UI.Temel;

namespace SanatMerkezi.UI.Formlar.Kayitlar
{
    /// <summary>SANATÇILAR LİSTESİ</summary>
    public class SanatciListeForm : ListeFormuBase<Sanatci>
    {
        private readonly SanatciServisi _servis = new SanatciServisi();

        public SanatciListeForm()
        {
            Text = "Sanatçılar";
        }

        protected override BaseServis<Sanatci> Servis => _servis;

        protected override void SutunlariOlustur()
        {
            // AdSoyad veritabanında yok ([NotMapped]); Ad + Soyad'dan hesaplanıyor ama tabloda gösterilebiliyor.
            gorunum.Columns.AddVisible(nameof(Sanatci.AdSoyad), "Ad Soyad");
            gorunum.Columns.AddVisible(nameof(Sanatci.DogumYili), "Doğum Yılı");
            gorunum.Columns.AddVisible(nameof(Sanatci.OlumYili), "Ölüm Yılı");
            gorunum.Columns.AddVisible(nameof(Sanatci.Uyruk), "Uyruk");
        }

        protected override Sanatci YeniKayit() => new Sanatci();

        protected override XtraForm DuzenlemeFormu(Sanatci kayit) => new SanatciDuzenleForm(kayit, _servis);
    }

    /// <summary>
    /// SANATÇI EKLEME / DÜZENLEME PENCERESİ
    ///
    /// Ad ve Soyad boş bırakılırsa hatayı Kisi sınıfının property'si verir (kapsülleme):
    /// "Ad boş bırakılamaz." -> Mesaj.HataGoster bunu ArgumentException olarak yakalayıp
    /// "Geçersiz Değer" başlıklı uyarıyla gösterir.
    /// </summary>
    public class SanatciDuzenleForm : DuzenlemeFormuBase<Sanatci>
    {
        private readonly TextEdit txtAd = new TextEdit();
        private readonly TextEdit txtSoyad = new TextEdit();
        private readonly SpinEdit spnDogumYili = YilKutusu();
        private readonly SpinEdit spnOlumYili = YilKutusu();
        private readonly TextEdit txtUyruk = new TextEdit();
        private readonly MemoEdit txtBiyografi = new MemoEdit();

        public SanatciDuzenleForm(Sanatci kayit, SanatciServisi servis)
            : base(kayit, servis, "Sanatçı", new Size(520, 420))
        {
        }

        protected override void AlanlariOlustur()
        {
            Alan("Ad", txtAd);
            Alan("Soyad", txtSoyad);
            Alan("Doğum yılı", spnDogumYili);
            Alan("Ölüm yılı", spnOlumYili);
            Alan("Uyruk", txtUyruk);
            Alan("Biyografi", txtBiyografi, 110);
        }

        protected override void FormaYaz(Sanatci kayit)
        {
            txtAd.Text = kayit.Ad;
            txtSoyad.Text = kayit.Soyad;
            spnDogumYili.EditValue = kayit.DogumYili;
            spnOlumYili.EditValue = kayit.OlumYili;
            txtUyruk.Text = kayit.Uyruk;
            txtBiyografi.Text = kayit.Biyografi;
        }

        protected override void FormdanOku(Sanatci kayit)
        {
            kayit.Ad = txtAd.Text;          // boşsa Kisi.Ad property'si ArgumentException fırlatır
            kayit.Soyad = txtSoyad.Text;
            kayit.DogumYili = BosOlabilenSayi(spnDogumYili);
            kayit.OlumYili = BosOlabilenSayi(spnOlumYili);
            kayit.Uyruk = txtUyruk.Text.Trim();
            kayit.Biyografi = txtBiyografi.Text.Trim();
        }
    }
}
