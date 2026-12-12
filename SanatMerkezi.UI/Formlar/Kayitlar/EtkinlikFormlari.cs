using DevExpress.Data;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.UI.Temel;

namespace SanatMerkezi.UI.Formlar.Kayitlar
{
    /// <summary>
    /// ETKİNLİKLER LİSTESİ
    ///
    /// - Tarihe göre sıralı
    /// - "Satılan / Kontenjan" ve "Kalan Yer" sütunları
    /// - Kontenjanı dolmuş etkinlikler KIRMIZI (DevExpress koşullu biçimlendirme: FormatRule)
    /// - "Sadece Yaklaşanlar" / "Tümü" düğmeleri (tablo filtresi)
    /// </summary>
    public class EtkinlikListeForm : ListeFormuBase<Etkinlik>
    {
        private readonly EtkinlikServisi _servis = new EtkinlikServisi();

        public EtkinlikListeForm()
        {
            Text = "Etkinlikler";
            // LocalDateTimeNow(): DevExpress filtre dilinde "şu an"
            Dugme("Sadece Yaklaşanlar", "Filter", () => gorunum.ActiveFilterString = "[Tarih] >= LocalDateTimeNow()", "Filtre");
            Dugme("Tümü", "ClearFilter", () => gorunum.ActiveFilterString = string.Empty, "Filtre");
        }

        protected override BaseServis<Etkinlik> Servis => _servis;

        protected override void SutunlariOlustur()
        {
            var tarih = gorunum.Columns.AddVisible(nameof(Etkinlik.Tarih), "Tarih");
            tarih.DisplayFormat.FormatType = DevExpress.Utils.FormatType.DateTime;
            tarih.DisplayFormat.FormatString = "dd.MM.yyyy ddd HH:mm";
            tarih.SortOrder = ColumnSortOrder.Ascending;

            gorunum.Columns.AddVisible(nameof(Etkinlik.Ad), "Etkinlik");
            gorunum.Columns.AddVisible(nameof(Etkinlik.TurMetni), "Tür");
            gorunum.Columns.AddVisible("Merkez.Ad", "Merkez");
            gorunum.Columns.AddVisible("Sergi.Ad", "Sergi");

            var ucret = gorunum.Columns.AddVisible(nameof(Etkinlik.Ucret), "Ücret");
            ucret.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            ucret.DisplayFormat.FormatString = "c0";        // Türkçe kültürde: ₺400

            gorunum.Columns.AddVisible(nameof(Etkinlik.DolulukMetni), "Satılan / Kontenjan");
            var kalan = gorunum.Columns.AddVisible(nameof(Etkinlik.KalanYer), "Kalan Yer");

            // KOŞULLU BİÇİMLENDİRME: kalan yer 0 ise tüm satır kırmızı
            gorunum.FormatRules.Add(new GridFormatRule
            {
                Column = kalan,
                ApplyToRow = true,
                Rule = new FormatConditionRuleExpression
                {
                    Expression = "[KalanYer] <= 0",
                    PredefinedName = "Red Text"
                }
            });

            // Açılışta sadece yaklaşan etkinlikler
            gorunum.ActiveFilterString = "[Tarih] >= LocalDateTimeNow()";
        }

        protected override Etkinlik YeniKayit() => new Etkinlik();

        protected override XtraForm DuzenlemeFormu(Etkinlik kayit) => new EtkinlikDuzenleForm(kayit, _servis);
    }

    /// <summary>
    /// ETKİNLİK EKLEME / DÜZENLEME PENCERESİ
    ///
    /// Tarih ve saat iki ayrı kutuda seçilir (DateEdit + saat listesi), kayıtta birleştirilir.
    /// Bağlı sergi isteğe bağlıdır: yanındaki X düğmesiyle bağlantı kaldırılabilir.
    /// Kurallar Business'ta: kontenjan en az 1, sergi aynı merkezde ve o tarihte açık olmalı,
    /// kontenjan satılan biletlerin altına düşürülemez...
    /// </summary>
    public class EtkinlikDuzenleForm : DuzenlemeFormuBase<Etkinlik>
    {
        private readonly TextEdit txtAd = new TextEdit();
        private readonly ImageComboBoxEdit cmbTur = new ImageComboBoxEdit();
        private readonly LookUpEdit lkpMerkez = new LookUpEdit();
        private readonly LookUpEdit lkpSergi = new LookUpEdit();
        private readonly DateEdit dtTarih = new DateEdit();
        private readonly ComboBoxEdit cmbSaat = new ComboBoxEdit();
        private readonly SpinEdit spnSure = new SpinEdit();
        private readonly SpinEdit spnKontenjan = new SpinEdit();
        private readonly SpinEdit spnUcret = new SpinEdit();
        private readonly MemoEdit txtAciklama = new MemoEdit();

        public EtkinlikDuzenleForm(Etkinlik kayit, EtkinlikServisi servis)
            : base(kayit, servis, "Etkinlik", new Size(560, 560))
        {
        }

        protected override void AlanlariOlustur()
        {
            cmbTur.Properties.Items.Add(new ImageComboBoxItem("Rehberli tur", EtkinlikTuru.RehberliTur));
            cmbTur.Properties.Items.Add(new ImageComboBoxItem("Atölye", EtkinlikTuru.Atolye));
            cmbTur.Properties.Items.Add(new ImageComboBoxItem("Söyleşi", EtkinlikTuru.Soylesi));
            cmbTur.Properties.Items.Add(new ImageComboBoxItem("Konser", EtkinlikTuru.Konser));
            cmbTur.Properties.Items.Add(new ImageComboBoxItem("Gösterim", EtkinlikTuru.Gosterim));

            lkpMerkez.Properties.DataSource = new MerkezServisi().Listele();
            lkpMerkez.Properties.DisplayMember = "Ad";
            lkpMerkez.Properties.ValueMember = "Id";
            lkpMerkez.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Merkez"));
            lkpMerkez.Properties.NullText = "Merkez seçin";

            lkpSergi.Properties.DataSource = new SergiServisi().Listele();
            lkpSergi.Properties.DisplayMember = "Ad";
            lkpSergi.Properties.ValueMember = "Id";
            lkpSergi.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Sergi"));
            lkpSergi.Properties.Columns.Add(new LookUpColumnInfo("Merkez.Ad", "Merkez"));
            lkpSergi.Properties.NullText = "(Sergiye bağlı değil)";
            // Yanına "X" düğmesi: sergi bağlantısını kaldırır
            lkpSergi.Properties.Buttons.Add(new EditorButton(ButtonPredefines.Delete));
            lkpSergi.ButtonClick += (gonderen, e) =>
            {
                if (e.Button.Kind == ButtonPredefines.Delete)
                    lkpSergi.EditValue = null;
            };

            // Saat seçenekleri: 08:00 - 22:00 arası, yarım saatte bir. Liste dışı yazı girilemez.
            for (int dakika = 8 * 60; dakika <= 22 * 60; dakika += 30)
                cmbSaat.Properties.Items.Add($"{dakika / 60:00}:{dakika % 60:00}");
            cmbSaat.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            SayiKutusu(spnSure, 1, 600, 0);
            SayiKutusu(spnKontenjan, 1, 1000, 0);
            SayiKutusu(spnUcret, 0, 100000, 2);
            spnUcret.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            spnUcret.Properties.DisplayFormat.FormatString = "c2";

            Alan("Etkinlik adı", txtAd);
            Alan("Tür", cmbTur);
            Alan("Merkez", lkpMerkez);
            Alan("Bağlı sergi", lkpSergi);
            Alan("Tarih", dtTarih);
            Alan("Saat", cmbSaat);
            Alan("Süre (dakika)", spnSure);
            Alan("Kontenjan", spnKontenjan);
            Alan("Ücret (tam bilet)", spnUcret);
            Alan("Açıklama", txtAciklama, 90);
        }

        private static void SayiKutusu(SpinEdit kutu, decimal enAz, decimal enFazla, int ondalik)
        {
            kutu.Properties.MinValue = enAz;
            kutu.Properties.MaxValue = enFazla;
            kutu.Properties.IsFloatValue = ondalik > 0;
        }

        protected override void FormaYaz(Etkinlik kayit)
        {
            txtAd.Text = kayit.Ad;
            cmbTur.EditValue = kayit.Tur;
            lkpMerkez.EditValue = kayit.MerkezId == 0 ? null : kayit.MerkezId;
            lkpSergi.EditValue = kayit.SergiId;
            dtTarih.DateTime = kayit.Tarih.Date;
            cmbSaat.EditValue = kayit.Tarih.ToString("HH:mm");
            spnSure.Value = kayit.SureDakika;
            spnKontenjan.Value = kayit.Kontenjan;
            spnUcret.Value = kayit.Ucret;
            txtAciklama.Text = kayit.Aciklama;
        }

        protected override void FormdanOku(Etkinlik kayit)
        {
            kayit.Ad = txtAd.Text.Trim();
            kayit.Tur = cmbTur.EditValue is EtkinlikTuru tur ? tur : EtkinlikTuru.RehberliTur;
            kayit.MerkezId = lkpMerkez.EditValue is int merkezId ? merkezId : 0;
            kayit.SergiId = lkpSergi.EditValue is int sergiId ? sergiId : null;

            // Tarih + saat birleştirilir. Saat "14:30" metninden TimeSpan'e çevrilir.
            TimeSpan saat = TimeSpan.TryParse(cmbSaat.Text, out TimeSpan s) ? s : TimeSpan.FromHours(10);
            kayit.Tarih = dtTarih.DateTime.Date + saat;

            kayit.SureDakika = (int)spnSure.Value;
            kayit.Kontenjan = (int)spnKontenjan.Value;     // negatifse Etkinlik.Kontenjan property'si hata verir (kapsülleme)
            kayit.Ucret = spnUcret.Value;
            kayit.Aciklama = txtAciklama.Text.Trim();
        }
    }
}
