namespace SanatMerkezi.Entities.Enumlar
{
    // ENUM (NUMARALANDIRMA):
    // Sabit seçenekleri "sihirli sayı" ya da serbest metin yerine
    // anlamlı isimlerle tutmamızı sağlar. Veritabanında int olarak saklanır.

    /// <summary>Etkinliğin türü.</summary>
    public enum EtkinlikTuru
    {
        RehberliTur = 1,
        Atolye = 2,
        Soylesi = 3,
        Konser = 4,
        Gosterim = 5
    }

    /// <summary>
    /// Bilet türü. Gişe ekranında kullanıcı bunu seçer,
    /// BiletFabrikasi bu değere göre doğru Bilet alt sınıfını üretir.
    /// </summary>
    public enum BiletTuru
    {
        Tam = 1,
        Ogrenci = 2,
        MuzeKart = 3
    }

    /// <summary>Personelin yetki seviyesi.</summary>
    public enum PersonelRolu
    {
        Yonetici = 1,
        GiseGorevlisi = 2
    }

    /// <summary>
    /// Eserin şu anki durumu (koleksiyon ekranındaki kartlarda gösterilir).
    /// Depoda = 0: Yeni eklenen bir eserin varsayılan durumu. Sıfır olması bilinçli:
    /// C#'ta bir enum alanına değer verilmezse 0 olur, böylece eser kendiliğinden "Depoda" sayılır.
    /// </summary>
    public enum EserDurumu
    {
        Depoda = 0,
        Sergide = 1,
        Restorasyonda = 2,
        OduncVerildi = 3
    }
}
