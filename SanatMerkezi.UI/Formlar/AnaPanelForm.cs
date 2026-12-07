using DevExpress.XtraEditors;
using SanatMerkezi.Business.Servisler;
using SanatMerkezi.UI.Yardimcilar;

namespace SanatMerkezi.UI.Formlar
{
    /// <summary>
    /// ANA PANEL (ilk sürüm)
    ///
    /// Şimdilik karşılama mesajı ve 4 özet kutusu. Sayılar Business katmanındaki servislerden
    /// geliyor; yani bu ekran açılabiliyorsa UI -> Business -> DataAccess -> Veritabanı
    /// zincirinin tamamı çalışıyor demektir.
    /// Grafikler ve ayrıntılı özetler planın 13. gününde eklenecek.
    /// </summary>
    public class AnaPanelForm : XtraForm
    {
        public AnaPanelForm()
        {
            Text = "Ana Panel";
            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            var lblHosgeldin = new LabelControl
            {
                Text = $"Hoş geldin, {Oturum.AktifPersonel?.AdSoyad}",
                Location = new Point(30, 25)
            };
            lblHosgeldin.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);

            var lblTarih = new LabelControl
            {
                Text = DateTime.Today.ToString("d MMMM yyyy, dddd"),
                Location = new Point(30, 68)
            };

            Controls.Add(lblHosgeldin);
            Controls.Add(lblTarih);

            // Özet kutuları. Hata olursa ekran yine açılsın, sayılar "-" görünsün.
            string merkez = "-", eser = "-", sergi = "-", etkinlik = "-";
            try
            {
                merkez = new MerkezServisi().Listele().Count.ToString();
                eser = new EserServisi().Listele().Count.ToString();
                sergi = new SergiServisi().Listele().Count(s => s.AktifMi).ToString();
                etkinlik = new EtkinlikServisi().YaklasanEtkinlikler().Count.ToString();
            }
            catch (Exception ex)
            {
                Mesaj.HataGoster(ex);
            }

            OzetKutusu(0, merkez, "Merkez");
            OzetKutusu(1, eser, "Koleksiyondaki eser");
            OzetKutusu(2, sergi, "Açık sergi");
            OzetKutusu(3, etkinlik, "Yaklaşan etkinlik");

            var lblNot = new LabelControl
            {
                Text = "Grafikler ve ayrıntılı özetler planın 13. gününde eklenecek.",
                Location = new Point(30, 250)
            };
            lblNot.Appearance.ForeColor = Color.Gray;
            Controls.Add(lblNot);
        }

        /// <summary>Soldan sıra numarasına göre yan yana bir özet kutusu çizer.</summary>
        private void OzetKutusu(int sira, string deger, string baslik)
        {
            var kutu = new PanelControl
            {
                Location = new Point(30 + sira * 220, 110),
                Size = new Size(200, 110)
            };

            var lblDeger = new LabelControl { Text = deger, Location = new Point(18, 14) };
            lblDeger.Appearance.Font = new Font("Segoe UI", 28F, FontStyle.Bold);

            var lblBaslik = new LabelControl { Text = baslik, Location = new Point(20, 72) };

            kutu.Controls.Add(lblDeger);
            kutu.Controls.Add(lblBaslik);
            Controls.Add(kutu);
        }
    }
}
