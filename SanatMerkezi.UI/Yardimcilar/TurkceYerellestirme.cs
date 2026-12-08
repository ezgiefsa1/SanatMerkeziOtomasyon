using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Localization;

namespace SanatMerkezi.UI.Yardimcilar
{
    /// <summary>
    /// DEVEXPRESS TÜRKÇE YERELLEŞTİRME
    ///
    /// DevExpress bileşenlerinin kendi yazıları (arama kutusu, "Find", "Yes/No" düğmeleri...)
    /// varsayılan olarak İngilizcedir. DevExpress bunları değiştirmek için "Localizer" sınıfları sunar.
    ///
    /// KALITIM + OVERRIDE: DevExpress'in hazır yerelleştirici sınıflarından türetip
    /// GetLocalizedString metodunu EZİYORUZ. Sadece istediğimiz metinleri değiştiriyor,
    /// geri kalan her şey için "base.GetLocalizedString(id)" ile atanın (İngilizce) metnine dönüyoruz.
    /// </summary>
    public static class TurkceYerellestirme
    {
        public static void Etkinlestir()
        {
            GridLocalizer.Active = new TurkceGridYerellestirici();
            Localizer.Active = new TurkceEditorYerellestirici();
        }
    }

    /// <summary>Tablo (GridControl) yazıları: arama kutusu, filtre, sütun menüsü.</summary>
    public class TurkceGridYerellestirici : GridLocalizer
    {
        public override string GetLocalizedString(GridStringId id)
        {
            return id switch
            {
                GridStringId.FindNullPrompt => "Aramak için yazın...",
                GridStringId.FindControlFindButton => "Bul",
                GridStringId.FindControlClearButton => "Temizle",
                GridStringId.MenuColumnSortAscending => "Artan sırala",
                GridStringId.MenuColumnSortDescending => "Azalan sırala",
                GridStringId.MenuColumnClearSorting => "Sıralamayı kaldır",
                GridStringId.MenuColumnBestFit => "En uygun genişlik",
                GridStringId.MenuColumnRemoveColumn => "Sütunu gizle",
                GridStringId.MenuColumnColumnCustomization => "Sütun seçici",
                GridStringId.GridGroupPanelText => "Gruplamak için bir sütun başlığını buraya sürükleyin",
                _ => base.GetLocalizedString(id)
            };
        }
    }

    /// <summary>Düzenleyici ve mesaj kutusu yazıları: Evet/Hayır/Tamam/İptal.</summary>
    public class TurkceEditorYerellestirici : Localizer
    {
        public override string GetLocalizedString(StringId id)
        {
            return id switch
            {
                StringId.XtraMessageBoxOkButtonText => "Tamam",
                StringId.XtraMessageBoxCancelButtonText => "İptal",
                StringId.XtraMessageBoxYesButtonText => "Evet",
                StringId.XtraMessageBoxNoButtonText => "Hayır",
                StringId.PictureEditMenuLoad => "Yükle...",
                StringId.PictureEditMenuSave => "Kaydet...",
                StringId.PictureEditMenuDelete => "Sil",
                StringId.PictureEditMenuCopy => "Kopyala",
                StringId.PictureEditMenuPaste => "Yapıştır",
                StringId.PictureEditMenuCut => "Kes",
                StringId.DateEditToday => "Bugün",
                StringId.DateEditClear => "Temizle",
                StringId.LookUpEditValueIsNull => "",
                _ => base.GetLocalizedString(id)
            };
        }
    }
}
