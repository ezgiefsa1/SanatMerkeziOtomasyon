using DevExpress.Data;
using DevExpress.XtraEditors;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities.Kisiler;
using SanatMerkezi.UI.Temel;

namespace SanatMerkezi.UI.Formlar.Kayitlar
{
    /// <summary>
    /// ZİYARETÇİLER LİSTESİ
    ///
    /// "Özet" sütunu, ÇOK BİÇİMLİLİĞİN arayüzdeki gösterimi:
    /// Her satır için Kisi sınıfındaki soyut BilgiOzeti() metodu çağrılıyor. Nesne Ziyaretci olduğu
    /// için Ziyaretci'nin ezdiği (override) hali çalışıyor: "Elif Kaya - Öğrenci".
    /// Bu sütun veritabanında yok; DevExpress'in "bağımsız sütun" (unbound column) özelliğiyle
    /// her satır çizilirken hesaplanıyor.
    /// </summary>
    public class ZiyaretciListeForm : ListeFormuBase<Ziyaretci>
    {
        private readonly ZiyaretciServisi _servis = new ZiyaretciServisi();

        public ZiyaretciListeForm()
        {
            Text = "Ziyaretçiler";
        }

        protected override BaseServis<Ziyaretci> Servis => _servis;

        protected override void SutunlariOlustur()
        {
            gorunum.Columns.AddVisible(nameof(Ziyaretci.AdSoyad), "Ad Soyad");
            gorunum.Columns.AddVisible(nameof(Ziyaretci.Telefon), "Telefon");
            gorunum.Columns.AddVisible(nameof(Ziyaretci.Email), "E-posta");
            gorunum.Columns.AddVisible(nameof(Ziyaretci.OgrenciMi), "Öğrenci");
            gorunum.Columns.AddVisible(nameof(Ziyaretci.MuzeKartVarMi), "Müzekart");
            gorunum.Columns.AddVisible(nameof(Ziyaretci.BultenAbonesi), "Bülten");
            gorunum.Columns.AddVisible(nameof(Ziyaretci.BiletSayisi), "Bilet Sayısı");

            // Çok biçimli "Özet" sütunu
            var ozet = gorunum.Columns.AddVisible("Ozet", "Özet (BilgiOzeti)");
            ozet.UnboundDataType = typeof(string);
            gorunum.CustomUnboundColumnData += (gonderen, e) =>
            {
                if (e.Column.FieldName == "Ozet" && e.IsGetData && e.Row is Kisi kisi)
                    e.Value = kisi.BilgiOzeti();     // Kisi türünden değişken, Ziyaretci'nin metodu çalışır
            };
        }

        protected override Ziyaretci YeniKayit() => new Ziyaretci();

        protected override XtraForm DuzenlemeFormu(Ziyaretci kayit) => new ZiyaretciDuzenleForm(kayit, _servis);
    }

    /// <summary>ZİYARETÇİ EKLEME / DÜZENLEME PENCERESİ</summary>
    public class ZiyaretciDuzenleForm : DuzenlemeFormuBase<Ziyaretci>
    {
        private readonly TextEdit txtAd = new TextEdit();
        private readonly TextEdit txtSoyad = new TextEdit();
        private readonly TextEdit txtTelefon = new TextEdit();
        private readonly TextEdit txtEmail = new TextEdit();
        private readonly CheckEdit chkOgrenci = new CheckEdit { Text = "Öğrenci (öğrenci bileti alabilir)" };
        private readonly CheckEdit chkMuzeKart = new CheckEdit { Text = "Müzekart sahibi (ücretsiz bilet alabilir)" };
        private readonly CheckEdit chkBulten = new CheckEdit { Text = "Bülten abonesi (e-posta gerekir)" };

        public ZiyaretciDuzenleForm(Ziyaretci kayit, ZiyaretciServisi servis)
            : base(kayit, servis, "Ziyaretçi", new Size(500, 380))
        {
        }

        protected override void AlanlariOlustur()
        {
            txtTelefon.Properties.NullValuePrompt = "ör. 0532 123 45 67";
            txtEmail.Properties.NullValuePrompt = "ör. ad@ornek.com";

            Alan("Ad", txtAd);
            Alan("Soyad", txtSoyad);
            Alan("Telefon", txtTelefon);
            Alan("E-posta", txtEmail);
            Alan(" ", chkOgrenci);
            Alan(" ", chkMuzeKart);
            Alan(" ", chkBulten);
        }

        protected override void FormaYaz(Ziyaretci kayit)
        {
            txtAd.Text = kayit.Ad;
            txtSoyad.Text = kayit.Soyad;
            txtTelefon.Text = kayit.Telefon;
            txtEmail.Text = kayit.Email;
            chkOgrenci.Checked = kayit.OgrenciMi;
            chkMuzeKart.Checked = kayit.MuzeKartVarMi;
            chkBulten.Checked = kayit.BultenAbonesi;
        }

        protected override void FormdanOku(Ziyaretci kayit)
        {
            kayit.Ad = txtAd.Text;          // boşsa Kisi.Ad property'si hata verir (kapsülleme)
            kayit.Soyad = txtSoyad.Text;
            kayit.Telefon = txtTelefon.Text.Trim();
            kayit.Email = txtEmail.Text.Trim();
            kayit.OgrenciMi = chkOgrenci.Checked;
            kayit.MuzeKartVarMi = chkMuzeKart.Checked;
            kayit.BultenAbonesi = chkBulten.Checked;
        }
    }
}
