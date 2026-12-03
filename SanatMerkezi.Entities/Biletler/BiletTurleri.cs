using SanatMerkezi.Entities.Enumlar;

namespace SanatMerkezi.Entities.Biletler
{
    /// <summary>TAM BİLET: Taban ücretin tamamını öder.</summary>
    public class TamBilet : Bilet
    {
        public override BiletTuru Tur => BiletTuru.Tam;
        public override string TurAdi => "Tam";

        public override decimal FiyatHesapla(decimal tabanUcret) => tabanUcret;
    }

    /// <summary>ÖĞRENCİ BİLETİ: %50 indirimli.</summary>
    public class OgrenciBilet : Bilet
    {
        public const decimal IndirimOrani = 0.50m;

        public override BiletTuru Tur => BiletTuru.Ogrenci;
        public override string TurAdi => "Öğrenci";

        public override decimal FiyatHesapla(decimal tabanUcret)
            => Math.Round(tabanUcret * (1 - IndirimOrani), 2);
    }

    /// <summary>
    /// MÜZEKART BİLETİ: Ücretsiz.
    /// BiletAciklamasi() metodunu da EZİYOR (override) çünkü "0,00 ₺" yazmak
    /// yerine "Ücretsiz" yazmasını istiyoruz. Virtual metot ezme örneği.
    /// </summary>
    public class MuzeKartBilet : Bilet
    {
        public override BiletTuru Tur => BiletTuru.MuzeKart;
        public override string TurAdi => "Müzekart";

        public override decimal FiyatHesapla(decimal tabanUcret) => 0m;

        public override string BiletAciklamasi() => "Müzekart bileti - Ücretsiz";
    }

    /// <summary>
    /// BİLET FABRİKASI (Factory tasarım deseni)
    ///
    /// Gişe ekranı hangi sınıfı oluşturacağını bilmek zorunda değildir;
    /// sadece "Öğrenci bileti istiyorum" der, fabrika doğru nesneyi üretir.
    /// Dönen değerin türü "Bilet"tir (ata sınıf), ama içindeki nesne
    /// OgrenciBilet'tir. FiyatHesapla() çağrılınca OgrenciBilet'in kuralı çalışır.
    /// </summary>
    public static class BiletFabrikasi
    {
        public static Bilet Olustur(BiletTuru tur)
        {
            return tur switch
            {
                BiletTuru.Tam => new TamBilet(),
                BiletTuru.Ogrenci => new OgrenciBilet(),
                BiletTuru.MuzeKart => new MuzeKartBilet(),
                _ => throw new ArgumentOutOfRangeException(nameof(tur), "Bilinmeyen bilet türü.")
            };
        }
    }
}
