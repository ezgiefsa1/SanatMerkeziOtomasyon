namespace SanatMerkezi.DataAccess.Context
{
    /// <summary>
    /// VERİTABANI BAĞLANTI AYARI
    ///
    /// Bağlantı cümlesi (connection string), programın hangi veritabanı sunucusuna
    /// ve hangi veritabanına bağlanacağını söyler.
    ///
    /// Varsayılan değer: bilgisayardaki SQL Server LocalDB, "SanatMerkeziDb" veritabanı.
    ///   Server=(localdb)\MSSQLLocalDB  -> Visual Studio ile gelen yerel SQL Server
    ///   Database=SanatMerkeziDb        -> Veritabanımızın adı (yoksa EF Core oluşturur)
    ///   Trusted_Connection=True        -> Windows kullanıcınla giriş yapılır, şifre yok
    ///
    /// GÜVENLİK NOTU: Bu varsayılan değerde şifre olmadığı için kodda durmasının sakıncası yok.
    /// Arayüz katmanında (UI) bu değer appsettings.json dosyasından okunup buraya atanacak.
    /// appsettings.json .gitignore'da olduğu için GitHub'a yüklenmeyecek.
    /// Böylece ileride şifreli bir sunucuya geçilirse şifre kodda yer almaz.
    /// </summary>
    public static class VeritabaniAyarlari
    {
        public static string BaglantiCumlesi { get; set; } =
            @"Server=(localdb)\MSSQLLocalDB;Database=SanatMerkeziDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";
    }
}
