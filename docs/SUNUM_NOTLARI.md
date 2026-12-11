# Sunum Notları

Bu dosya her gün büyüyecek. Sunumda hocaya anlatacağın her şey, nerede olduğu ve sorulabilecek sorular burada.

---

## GÜN 1: Proje kurulumu ve Entities (Varlıklar) katmanı

### Ne yaptık?

1. Visual Studio'da boş bir **Solution** (çözüm) oluşturduk: `SanatMerkeziOtomasyon`
2. İçine ilk projeyi ekledik: `SanatMerkezi.Entities` (Sınıf Kitaplığı, .NET 10)
3. Veritabanındaki her tabloya karşılık gelen C# sınıflarını yazdık.
4. GitHub reposu açıp ilk commit'leri attık. `.gitignore` ile gizli dosyaların yüklenmesini engelledik.

### Katmanlı mimari nedir? (Hoca kesin sorar)

Projeyi 4 ayrı projeye böleceğiz. Her birinin tek bir görevi var:

```
UI (Arayüz)  →  Business (İş kuralları)  →  DataAccess (Veritabanı)
       \               |                        /
        └──────── Entities (Varlıklar) ────────┘
```

- **Entities**: Sadece veri yapıları. Hiçbir katmana bağımlı değil, herkes onu kullanır.
- **DataAccess**: Veritabanıyla konuşan tek katman.
- **Business**: Kurallar ("kontenjan doluysa bilet satma", "bitiş tarihi başlangıçtan önce olamaz").
- **UI**: Sadece ekranlar. Veritabanına doğrudan erişmez, Business'ı çağırır.

**Neden?** Biri değişince diğeri etkilenmez. Örneğin yarın SQL Server yerine PostgreSQL kullanırsak sadece DataAccess değişir, ekranlara dokunmayız.

### Hangi OOP kavramı nerede?

| Kavram | Nerede | Bir cümleyle anlatım |
|---|---|---|
| **Soyut sınıf (abstract)** | `BaseEntity`, `Kisi`, `Bilet` | Tek başına nesnesi oluşturulamayan, sadece ata olarak kullanılan sınıf. `new Bilet()` hata verir. |
| **Kalıtım (inheritance)** | `Sanatci : Kisi`, `Kisi : BaseEntity` | Sanatçı; Id, Ad, Soyad alanlarını yeniden yazmadan atasından alıyor. |
| **Kapsülleme (encapsulation)** | `Kisi.Ad`, `Etkinlik.Kontenjan`, `Etkinlik.Ucret` | Değer `private` alanda tutuluyor, property'nin `set` bloğu kontrol ediyor. Negatif kontenjan veya boş ad hiçbir şekilde atanamaz. |
| **Çok biçimlilik (polymorphism)** | `Bilet.FiyatHesapla()`, `Kisi.BilgiOzeti()` | Aynı metot adı, nesnenin türüne göre farklı çalışıyor. |
| **abstract vs virtual metot** | `FiyatHesapla()` abstract, `BiletAciklamasi()` virtual | abstract: gövdesi yok, ezmek zorunlu. virtual: gövdesi var, ezmek isteğe bağlı. `MuzeKartBilet` ezip "Ücretsiz" yazdırıyor. |
| **Generic koleksiyon** | `List<Eser> Eserler`, `List<Bilet> Biletler` | Tür güvenli liste: içine yalnızca o türden nesne eklenebilir. |
| **Enum** | `BiletTuru`, `EtkinlikTuru`, `PersonelRolu` | Sabit seçenekleri sayı/metin yerine anlamlı isimlerle tutmak. |
| **Factory (Fabrika) deseni** | `BiletFabrikasi.Olustur()` | Gişe "öğrenci bileti" der, fabrika doğru sınıfı üretir. |

### Çok biçimliliği anlatırken kullanacağın örnek

Sunumda en çok bunu göster, en net örnek bu:

```csharp
Bilet b1 = BiletFabrikasi.Olustur(BiletTuru.Tam);
Bilet b2 = BiletFabrikasi.Olustur(BiletTuru.Ogrenci);
Bilet b3 = BiletFabrikasi.Olustur(BiletTuru.MuzeKart);

b1.FiyatHesapla(150);   // 150
b2.FiyatHesapla(150);   // 75
b3.FiyatHesapla(150);   // 0
```

**Anlatım:** "Üç değişkenin türü de `Bilet`. Ama içlerindeki nesneler farklı. `FiyatHesapla` çağrıldığında hangi kodun çalışacağına program çalışırken, nesnenin gerçek türüne bakılarak karar veriliyor. if/else yazmadım. Yarın 'Engelli Bileti' eklemek istesem sadece yeni bir sınıf yazarım, mevcut koda dokunmam."

### Tablolar ve ilişkiler (ER şeması)

| Tablo | Önemli alanlar | İlişki |
|---|---|---|
| Merkez | Ad, Adres, CalismaSaatleri | 1 merkez → N sergi, N etkinlik |
| Sanatci | Ad, Soyad, DogumYili, Uyruk | 1 sanatçı → N eser |
| Eser | Ad, Yil, Teknik, **SanatciId** | N eser ↔ N sergi (**çoka-çok**) |
| Sergi | Ad, BaslangicTarihi, BitisTarihi, **MerkezId** | 1 sergi → N etkinlik |
| Etkinlik | Ad, Tur, Tarih, Kontenjan, Ucret, **MerkezId**, **SergiId** | 1 etkinlik → N bilet |
| Ziyaretci | Ad, Soyad, Telefon, OgrenciMi, MuzeKartVarMi | 1 ziyaretçi → N bilet |
| Bilet | Fiyat, SatisTarihi, **EtkinlikId**, **ZiyaretciId**, BiletTipi | |
| Personel | KullaniciAdi, SifreHash, Rol | Giriş için |

Kalın yazılanlar **yabancı anahtar (foreign key)**.

### Hocanın sorabileceği sorular

**S: Neden `Kisi` sınıfını abstract yaptın?**
C: Gerçek hayatta sadece "kişi" diye bir kayıt yok; her kişi ya sanatçı, ya ziyaretçi, ya personel. Ortak alanları (ad, soyad) tekrar yazmamak için ata sınıf yaptım, ama tek başına nesne oluşturulmasın diye abstract yaptım.

**S: Kapsüllemeyi nerede kullandın?**
C: `Etkinlik.Kontenjan` property'sinde. Değer `_kontenjan` adlı private alanda duruyor. Dışarıdan biri `etkinlik.Kontenjan = -5` derse `set` bloğu hata fırlatıyor. Kural sınıfın içinde olduğu için programın hiçbir yerinde geçersiz bir etkinlik oluşamaz.

**S: Çoka-çok ilişki nerede, nasıl tutuluyor?**
C: Eser ile Sergi arasında. Bir eser birden çok sergide, bir sergide birden çok eser olabilir. İki sınıfta da birbirinin listesi var (`Eser.Sergiler`, `Sergi.Eserler`). EF Core bunu görünce veritabanında otomatik bir ara tablo oluşturuyor.

**S: Bilet türleri veritabanında nasıl tutuluyor? 3 ayrı tablo mu?**
C: Hayır, tek tablo. EF Core'un TPH (Table Per Hierarchy) yöntemi. "BiletTipi" adında bir sütun satırın hangi türden olduğunu tutuyor. Veriyi okurken EF Core bu sütuna bakıp doğru sınıfın nesnesini oluşturuyor.

**S: `AdSoyad` veritabanında var mı?**
C: Yok. `[NotMapped]` ile işaretledim. Ad ve Soyad'dan anında hesaplanıyor, sadece ekranda göstermek için.

**S: Şifreleri nasıl saklıyorsun?**
C: Açık metin olarak değil, SHA-256 özeti (hash) olarak. Girişte yazılan şifrenin özeti alınıp karşılaştırılıyor. (Kodunu 5. gün yazacağız.)

---

## GÜN 2: Veri Erişim Katmanı (DataAccess) ve veritabanının oluşturulması

### Ne yaptık?

1. `SanatMerkezi.DataAccess` adlı ikinci projeyi ekledik ve ona `SanatMerkezi.Entities` referansı verdik.
2. NuGet'ten **Entity Framework Core 10** paketlerini kurduk (SqlServer, Tools, Design).
3. `SanatMerkeziContext` sınıfını yazdık: C# sınıfları ile veritabanı arasındaki köprü.
4. Her tablonun kurallarını (zorunlu alan, uzunluk, ilişki) ayrı **yapılandırma sınıflarında** yazdık.
5. **Migration** ile veritabanını SQL Server LocalDB'de oluşturduk.
6. Kalıcı sergiler için `Sergi.BitisTarihi` alanını boş bırakılabilir (`DateTime?`) yaptık.

### Entity Framework Core nedir? (Hoca sorabilir)

Bir **ORM** (Object-Relational Mapping / Nesne-İlişkisel Eşleme) aracıdır. C# nesneleri ile veritabanı tablolarını birbirine eşler:

| C# tarafı | Veritabanı tarafı |
|---|---|
| `class Merkez` | `Merkezler` tablosu |
| `Merkez.Ad` property'si | `Ad` sütunu |
| `new Merkez { ... }` nesnesi | Bir satır |
| `Eser.SanatciId` | Yabancı anahtar (foreign key) |

Avantajı: SQL yazmadan `context.Merkezler.Add(merkez); context.SaveChanges();` diyerek kayıt ekleriz. EF Core bunu arka planda `INSERT INTO Merkezler ...` komutuna çevirir.

**Code First yaklaşımı:** Önce C# sınıflarını yazdık, veritabanını EF Core onlardan oluşturdu. (Tersi "Database First": önce veritabanı tasarlanır, sınıflar ondan üretilir.)

### Migration nedir?

Veritabanı şemasının **sürüm geçmişi**. Kod için Git ne ise, veritabanı yapısı için migration odur.

- `Add-Migration IlkKurulum` → Sınıflara bakıp "veritabanını bu hale getirmek için ne gerekiyor" sorusunun cevabını C# dosyası olarak yazar (`Migrations` klasörü).
- `Update-Database` → O dosyayı çalıştırır, tablolar SQL Server'da oluşur.

İleride bir sınıfa alan eklersek yeni bir migration açarız; EF Core sadece farkı uygular, mevcut veriler silinmez.

### Bu katmandaki OOP kavramları

| Kavram | Nerede | Anlatım |
|---|---|---|
| **Kalıtım + override** | `SanatMerkeziContext : DbContext` | EF Core'un hazır sınıfından türettik, `OnConfiguring` ve `OnModelCreating` metotlarını ezdik. |
| **Arayüz (interface)** | `IEntityTypeConfiguration<T>` | Her tablo yapılandırma sınıfı bu arayüzü uyguluyor, yani `Configure` metodunu yazmayı taahhüt ediyor. |
| **Generic + kısıt** | `KisiYapilandirmasi<T> where T : Kisi` | Ad/Soyad kuralları bir kez yazıldı; T yalnızca Kisi'den türeyen sınıflar olabilir. |
| **Soyut sınıf + virtual/base** | `SanatciYapilandirmasi.Configure` | Önce `base.Configure(builder)` ile ortak kurallar, sonra sanatçıya özel kurallar. |
| **static sınıf** | `VeritabaniAyarlari` | Nesnesi oluşturulmaz; uygulama boyunca tek bir bağlantı ayarı tutar. |

### Önemli tasarım kararları

**1. Silme davranışı neden `Restrict`?**
Varsayılan davranış "Cascade" olsaydı bir merkezi silince ona bağlı bütün sergiler, etkinlikler ve satılmış biletler de silinirdi. `Restrict` ile bağlı kaydı olan bir merkez silinemez. Ayrıca SQL Server, aynı tabloya iki farklı yoldan zincirleme silme gelmesine (Merkez → Etkinlik ve Merkez → Sergi → Etkinlik) izin vermiyor; Restrict bu hatayı da önlüyor.

**2. Bilet türleri tek tabloda (TPH)**
`TamBilet`, `OgrenciBilet`, `MuzeKartBilet` tek `Biletler` tablosunda. `BiletTipi` sütunu ("Tam", "Ogrenci", "MuzeKart") satırın hangi sınıfa ait olduğunu söylüyor. Veritabanında Biletler tablosunu açıp bu sütunu gösterebilirsin.

**3. Çoka-çok ara tablo**
`SergiEserleri` tablosunu biz yazmadık. EF Core, `Eser.Sergiler` ve `Sergi.Eserler` listelerini görünce otomatik oluşturdu. İçinde sadece iki sütun var: `EserlerId`, `SergilerId`.

**4. Bağlantı cümlesi neden kodda?**
Varsayılan LocalDB bağlantısında şifre yok (Windows oturumuyla bağlanıyor), yani gizli bilgi değil. Arayüz katmanını yazdığımızda gerçek değer `appsettings.json` dosyasından okunacak ve o dosya `.gitignore`'da olduğu için GitHub'a gitmeyecek.

**5. Gerçek kurumdan uyarlanmış örnek veriler**
Örnek veriler (3. gün), İzmir'deki Arkas Sanat merkezlerinin internet sitesindeki bilgilerden uyarlanacak. Merkez adlarından kurum adı çıkarıldı; fiyat ve kontenjanlar örnek amaçlı. Raporda kaynak olarak belirtilecek.

### Oluşan tablolar

`Merkezler`, `Sanatcilar`, `Eserler`, `Sergiler`, `SergiEserleri` (ara tablo), `Etkinlikler`, `Ziyaretciler`, `Biletler`, `Personeller` ve EF Core'un migration geçmişini tuttuğu `__EFMigrationsHistory`.

### Hocanın sorabileceği sorular

**S: Neden ADO.NET değil de EF Core kullandın?**
C: ADO.NET'te her işlem için SQL komutunu elle yazmam, parametreleri tek tek eklemem ve gelen satırları elle nesneye çevirmem gerekirdi. EF Core bunları otomatik yapıyor, kod daha kısa ve hata riski daha düşük. Ayrıca LINQ ile tür güvenli sorgu yazabiliyorum; sütun adını yanlış yazarsam derleme hatası alırım.

**S: Tabloları nasıl oluşturdun?**
C: Code First yaklaşımıyla. Sınıfları ve kurallarını yazdım, `Add-Migration` ile migration oluşturdum, `Update-Database` ile veritabanına uyguladım.

**S: `Kisi` için neden tablo yok?**
C: `Kisi` soyut bir sınıf ve hiçbir DbSet'te yok. EF Core onu tablo olarak eşlemiyor; Sanatçı, Ziyaretçi ve Personel kendi tablolarında, Kisi'den aldıkları Ad/Soyad sütunlarıyla birlikte duruyor.

**S: Kapsüllemedeki kontrol (negatif kontenjan) veritabanından okurken sorun çıkarmıyor mu?**
C: Hayır. EF Core, `_kontenjan` gibi alt çizgiyle başlayan özel alanları (backing field) otomatik tanıyor ve veritabanından okurken değeri doğrudan bu alana yazıyor. Kontrol sadece programın içinden değer atanırken çalışıyor.

---

## GÜN 3: Generic Repository ve örnek veriler

### Ne yaptık?

1. `IRepository<T>` arayüzünü ve onu uygulayan `Repository<T>` sınıfını yazdık: ekle, listele, güncelle, sil işlemleri tüm tablolar için tek yerde.
2. Etkinliklere özel sorgular için `EtkinlikRepository` yazdık (yaklaşan etkinlikler, satılan bilet sayısı, kalan kontenjan).
3. Veritabanını gerçek bir kurumdan uyarlanmış örnek verilerle doldurduk: 7 merkez, 15 sanatçı, 14 eser, 6 sergi, 24 etkinlik, 10 ziyaretçi, 2 personel ve satılmış biletler.

### Repository deseni nedir? (Hoca kesin sorar)

Veritabanı işlemlerini tek bir sınıfta toplayan bir tasarım desenidir. Üst katmanlar "nasıl" kaydedildiğini bilmez, sadece "kaydet" der.

```csharp
using var context = new SanatMerkeziContext();
IRepository<Merkez> repo = new Repository<Merkez>(context);

repo.Ekle(new Merkez { Ad = "Sanat Merkezi Urla" });
List<Merkez> hepsi = repo.TumunuGetir();
List<Eser> eserler = new Repository<Eser>(context).TumunuGetir(e => e.Sanatci);  // sanatçısıyla birlikte
```

### Bu katmandaki OOP kavramları

| Kavram | Nerede | Anlatım |
|---|---|---|
| **Generic sınıf ve arayüz** | `IRepository<T>`, `Repository<T>` | Ekle/sil/güncelle kodu bir kez yazıldı, 8 tablonun hepsinde kullanılıyor. |
| **Generic kısıt** | `where T : BaseEntity` | T sadece bir varlık olabilir; `Repository<string>` derleme hatası verir. Her T'nin `Id`'si olduğu garanti. |
| **Arayüz** | `IRepository<T>` | Üst katmanlar somut sınıfa değil arayüze bağlanacak. Yarın veri erişim yöntemi değişse servisler etkilenmez. |
| **Arayüz kalıtımı** | `IEtkinlikRepository : IRepository<Etkinlik>` | Genel metotları devralıp etkinliğe özel metotlar ekliyor. |
| **Generic sınıftan kalıtım** | `EtkinlikRepository : Repository<Etkinlik>` | Ekle/Sil'i yeniden yazmadan kullanıyor, sadece özel sorguları ekliyor. |
| **protected** | `_context`, `Tablo`, `SorguHazirla` | Dışarıdan erişilemez ama alt sınıflar kullanabilir. |
| **virtual** | `TumunuGetir`, `Ekle`, `Sil`... | Alt sınıflar gerekirse davranışı değiştirebilir. |
| **static sınıf** | `OrnekVeriYukleyici` | Nesnesi oluşturulmayan, tek görevli yardımcı sınıf. |
| **Çok biçimlilik (tekrar)** | Örnek bilet satışı | `BiletFabrikasi.Olustur(tur)` ile üretilen nesnenin `FiyatHesapla()` metodu, öğrenciye 200 ₺, müzekartlıya 0 ₺, diğerlerine 400 ₺ hesaplıyor. |

### LINQ ve lambda ifadeleri

`repo.Filtrele(s => s.MerkezId == 3)` gibi yazımlarda `s => s.MerkezId == 3` bir **lambda ifadesi**dir: "her s için, MerkezId'si 3 mü?" anlamına gelir. EF Core bu ifadeyi SQL'e çevirir: `WHERE MerkezId = 3`. Bu yüzden parametre türü `Func` değil `Expression<Func<...>>`: EF Core ifadeyi çalıştırmıyor, okuyup SQL'e dönüştürüyor.

`Include(e => e.Sanatci)` → SQL'deki `JOIN`: eserlerle birlikte sanatçı bilgisini de tek sorguda getirir.

### Örnek veriler nereden geldi?

| Veri | Kaynak |
|---|---|
| 7 merkez, adresler, ziyaret saatleri | arkassanat.com İletişim ve Ziyaret sayfaları ("Arkas" adı çıkarıldı) |
| Sergiler | Güncel sergiler (Lumina, Türk Resmi, Anadolu Halıları, Koleksiyon, Vasarely...) |
| Etkinlikler | Aralık 2026 programı; tekrarlanan etkinlikler sunum dönemine (Ocak başı) kadar çoğaltıldı |
| Sanatçılar ve eserler | Koleksiyon sayfası (Courbet, Sisley, Rodin, Dalí, Braque, Şeker Ahmet Paşa...) |
| Bilet fiyatları | Sitedeki genel giriş ücreti: tam 400 ₺, indirimli 200 ₺. Bu, `OgrenciBilet`'in %50 indirim kuralıyla birebir uyuşuyor. |
| Ziyaretçiler, personel | Hayali |

**Demoda kullanabileceğin hazır durumlar:**
- "Aileyle Keşif: Renklerin Sesi" (27 Aralık, Mistral) → kontenjan 8, 8 bilet satılmış: **dolu**. Gişe ekranında kontenjan uyarısını göstermek için.
- "Koleksiyonda Türk Resmi", "Koleksiyon" gibi sergilerin bitiş tarihi yok: **kalıcı sergi** örneği.
- Giriş bilgileri: `admin` / `admin123` (yönetici), `gise1` / `gise123` (gişe görevlisi).

### Veriler nasıl yükleniyor?

`SanatMerkeziContext.OnConfiguring` içinde EF Core'un `UseSeeding` özelliğini kullandık. `Update-Database` komutu ya da uygulama açılışı sırasında `OrnekVeriYukleyici.Yukle()` otomatik çağrılıyor. Merkezler tablosu doluysa hiçbir şey yapmıyor, yani veriler iki kez eklenmiyor.

### Hocanın sorabileceği sorular

**S: Repository kullanmasaydın ne olurdu?**
C: Her ekranda ve serviste `context.Merkezler.Add(...)`, `context.SaveChanges()` gibi kodları tekrar tekrar yazmam gerekirdi. Repository ile bu işlemler tek yerde; bir değişiklik gerekirse sadece orayı düzeltirim.

**S: `Repository<T>` ve `EtkinlikRepository` arasındaki fark ne?**
C: `Repository<T>` her tabloda ortak olan işleri yapıyor. `EtkinlikRepository` ondan kalıtım alıyor, ortak işleri hazır kullanıyor ve sadece etkinliklere özel sorguları ekliyor (kalan kontenjan gibi).

**S: Şifreleri nasıl sakladın?**
C: SHA-256 özeti olarak. Örneğin "admin123" veritabanında `240be518...` şeklinde duruyor. Özetten şifreye geri dönülemez. Girişte yazılan şifrenin özeti alınıp bu değerle karşılaştırılacak (5. gün).

**S: Veriler gerçek mi?**
C: Merkez, sergi, etkinlik, sanatçı ve eser bilgileri Arkas Sanat'ın sitesinden uyarlandı, kurum adını çıkardım. Ziyaretçiler ve personel hayali, atölye ücretleri ve kontenjanlar örnek. Raporda kaynak olarak belirttim.

---

## GÜN 4: Föy kontrolü, ayar dosyası, eser alanları ve Business katmanı

### Föy kontrolü sonucu yapılan iki düzeltme

**1. Bağlantı cümlesi koddan çıkarıldı (föy kuralı)**
Föy: *"Kod içinde parola, API anahtarı veya bağlantı dizesi paylaşmayın; bunları repoya yüklemeyin."*
- Bağlantı cümlesi artık çözüm klasöründeki `appsettings.json` dosyasında. Bu dosya `.gitignore`'da, GitHub'a gitmiyor.
- Repoda sadece içi boş şablon var: `appsettings.example.json`. Projeyi indiren kişi kopyalayıp kendi değerini yazıyor.
- `UygulamaAyarlari` sınıfı dosyayı, programın çalıştığı klasörden başlayıp üst klasörlere çıkarak arıyor. Dosya yoksa "şablonu kopyalayın" diyen açıklayıcı bir hata veriyor.
- 11. günde yapay zeka API anahtarı da aynı dosyaya girecek.

**2. Koleksiyon ekran tasarımına göre Eser'e iki alan eklendi**
- `Gorsel` (`byte[]`, SQL Server'da `varbinary(max)`): resim dosyası doğrudan veritabanında. Uygulama başka bilgisayara taşınınca resimler kaybolmuyor.
- `Durum` (`EserDurumu` enum): Depoda, Sergide, Restorasyonda, Ödünç verildi.
- Yeni migration: `EserGorselVeDurum`. İçinde sadece iki `AddColumn` komutu var. **Migration'ın değeri burada görünüyor:** tabloyu silip baştan kurmadan sadece farkı uyguluyor.

### Business (İş Kuralları) katmanı nedir?

Arayüz ile veritabanı arasındaki "kontrol noktası":

```
UI (form)  ──►  Servis: kurallar uygun mu?  ──►  Repository  ──►  Veritabanı
                     │
                     └── uygun değilse: DogrulamaException ("Bitiş tarihi başlangıçtan önce olamaz")
```

Arayüz hiçbir zaman doğrudan veritabanına gitmeyecek, her zaman servisi çağıracak.

### Şablon Metot (Template Method) deseni: `BaseServis<T>`

Projenin en önemli tasarım kararlarından biri. Sunumda mutlaka anlat.

```csharp
public abstract class BaseServis<T> where T : BaseEntity
{
    public virtual void Ekle(T varlik)
    {
        DogrulaVeyaFirlat(varlik);          // 1. adım: doğrula
        Calistir(repo => repo.Ekle(varlik)); // 2. adım: kaydet
    }

    protected abstract void Dogrula(T varlik, List<string> hatalar);  // kurallar alt sınıfta
}

public class SergiServisi : BaseServis<Sergi>
{
    protected override void Dogrula(Sergi sergi, List<string> hatalar)
    {
        if (sergi.BitisTarihi < sergi.BaslangicTarihi)
            hatalar.Add("Bitiş tarihi başlangıç tarihinden önce olamaz.");
    }
}
```

**Anlatım:** "Ekleme işleminin adımları her tablo için aynı: önce doğrula, sonra kaydet. Bu adımları ata sınıfta bir kez yazdım. Ama 'doğrula' adımının içeriği her tabloda farklı, o yüzden `Dogrula` metodunu `abstract` bıraktım ve her servis kendi kurallarını yazdı. `Ekle` çağrıldığında hangi `Dogrula`'nın çalışacağı nesnenin türüne göre belirleniyor. Bu çok biçimlilik."

### Servisler ve kuralları

| Servis | Önemli kurallar |
|---|---|
| `MerkezServisi` | Ad zorunlu, aynı adda iki merkez olamaz, telefon 10-11 hane |
| `SanatciServisi` | Doğum yılı 1000 ile bu yıl arası, ölüm yılı doğumdan önce olamaz |
| `EserServisi` | Ad ve sanatçı zorunlu, eser yılı gelecekte olamaz, **eser sanatçının doğumundan önce yapılmış olamaz**, görsel en fazla 5 MB |
| `SergiServisi` | Ad ve merkez zorunlu, bitiş tarihi başlangıçtan önce olamaz (kalıcı sergide atlanır). Ayrıca çoka-çok ilişkiyi yöneten `EserleriAyarla` |
| `EtkinlikServisi` | Kontenjan en az 1, süre 1-600 dk, yeni etkinlik geçmiş tarihe eklenemez, **bağlı sergi aynı merkezde ve o tarihte açık olmalı**, **kontenjan satılan bilet sayısının altına düşürülemez** |
| `ZiyaretciServisi` | Telefon veya e-postadan en az biri, e-posta formatı (Regex), bülten için e-posta zorunlu. Ayrıca gişe için `Ara` |

### Özel istisna (exception) sınıfları

```
Exception (.NET)
  └── SanatMerkeziException          ← projenin tüm iş hatalarının atası
        ├── DogrulamaException       ← girilen veri kurallara uymuyor (birden fazla mesaj taşır)
        ├── KayitBulunamadiException ← Id'si verilen kayıt yok
        ├── IliskiliKayitException   ← bağlı kaydı olduğu için silinemez
        └── KontenjanDoluException   ← kontenjan dolu (etkinlik adı, kalan yer bilgisini taşır)
```

**Neden kendi istisnalarımız?** Arayüz hatanın **türüne** göre farklı davranabiliyor:

```csharp
try
{
    sergiServisi.Ekle(sergi);
}
catch (DogrulamaException ex)      // kullanıcı hatası: sarı uyarı, hangi alanlar yanlış
{ ... }
catch (SanatMerkeziException ex)   // diğer iş kuralı hataları
{ ... }
catch (Exception ex)               // beklenmeyen hata: kırmızı mesaj
{ ... }
```

**Sıra önemli:** Önce en özel tür (`DogrulamaException`), en sonda en genel (`Exception`). Tersi olursa genel olan her şeyi yakalar, özel bloklar hiç çalışmaz.

**Silme hatasının çevrilmesi:** Bir merkezi silmeye çalıştığımızda ona bağlı sergi varsa SQL Server, Restrict kuralı yüzünden teknik bir hata (`DbUpdateException`) veriyor. `BaseServis.Sil` bu hatayı yakalayıp kullanıcının anlayacağı bir mesajla `IliskiliKayitException`'a çeviriyor: *"Bu merkeze bağlı sergi veya etkinlikler var. Önce onları silin..."*

### Bu katmandaki diğer OOP kavramları

| Kavram | Nerede |
|---|---|
| **Soyut generic sınıf** | `BaseServis<T>` |
| **abstract property** | `KayitTuruAdi`: her servis kendi adını verir ("Merkez", "Sergi") |
| **virtual property, override** | `SilmeEngeliMesaji`, `ListeIliskileri` (EserServisi sanatçıyı da getirir) |
| **virtual metot ile bağımlılık değiştirme** | `EtkinlikServisi.RepositoryOlustur` → generic repository yerine `EtkinlikRepository` |
| **IReadOnlyList** | `DogrulamaException.Hatalar`: dışarıdan okunabilir ama değiştirilemez (kapsülleme) |
| **static sınıf, Regex** | `DogrulamaKurallari.EmailKontrol` |
| **using ile kaynak yönetimi** | Her işlemde veritabanı bağlantısı açılıp mutlaka kapatılıyor |
| **Delegeler (Func, Action)** | `Calistir(repo => repo.Ekle(varlik))`: "repository ile şunu yap" işini parametre olarak veriyoruz |

### Hocanın sorabileceği sorular

**S: Doğrulamayı neden formda değil de serviste yaptın?**
C: Kurallar formda olsaydı, aynı veriyi kaydeden her ekranda tekrar yazmam gerekirdi; birinde unutursam hatalı veri girerdi. Servisteyse veri hangi ekrandan gelirse gelsin aynı kurallardan geçiyor. Ayrıca katmanlı mimarinin gereği: arayüz sadece göstermekle, iş katmanı kurallarla ilgilenir.

**S: Kapsülleme (Kisi.Ad, Etkinlik.Kontenjan) ile servis doğrulaması arasındaki fark ne?**
C: Property içindeki kontrol, nesnenin hiçbir zaman geçersiz duruma düşmemesini sağlıyor (negatif kontenjan atanamaz). Servis doğrulaması ise veritabanına bakmayı gerektiren iş kurallarını kontrol ediyor: aynı adda merkez var mı, kaç bilet satılmış, sanatçı ne zaman doğmuş.

**S: Neden tüm hataları tek mesajda topluyorsun?**
C: Kullanıcı formda üç alanı yanlış doldurduysa, üç kez "kaydet"e basıp her seferinde bir hata görmesin diye. `DogrulamaException` tüm mesajları bir listede taşıyor.

**S: Her işlemde neden yeni bir DbContext açıyorsun?**
C: Masaüstü uygulamasında bir bağlamı uzun süre açık tutarsam, başka bir ekranda yapılan değişiklikleri göremeyebilirim (eski veri). Her işlemde yeni bağlam açıp `using` ile kapatmak güncel veriyi garanti ediyor ve bağlantının mutlaka kapanmasını sağlıyor.

---

## GÜN 5: Bilet satışı, giriş ve DevExpress kurulumu

### Ne yaptık?

1. `BiletServisi`: bilet satışı, iptal, satış listeleri
2. `GirisServisi` + `SifreYardimcisi` (SHA-256) + `Oturum`
3. `SistemServisi`: uygulama açılırken veritabanını hazırlama
4. `GirisBasarisizException` istisna sınıfı
5. DevExpress 26.1 deneme sürümü kuruldu (30 gün: 7 Aralık 2026 – 6 Ocak 2027)

### Bilet satışının kuralları (`BiletServisi.BiletSat`)

1. Oturum açık olmalı (satışı kimin yaptığı bilete yazılıyor)
2. Tek seferde 1–10 bilet
3. Başlamış ya da geçmiş etkinliğe bilet satılamaz
4. Öğrenci bileti yalnızca öğrenciye, müzekart bileti yalnızca müzekartlıya
5. Kontenjan yetmezse `KontenjanDoluException`

**Çok biçimlilik burada gerçekten çalışıyor:**
```csharp
Bilet bilet = BiletFabrikasi.Olustur(tur);          // TamBilet / OgrenciBilet / MuzeKartBilet
bilet.Fiyat = bilet.FiyatHesapla(etkinlik.Ucret);  // hangi kural çalışacağı nesnenin türüne göre
```

### İşlem (transaction) nedir? (Hoca sorabilir)

Birden fazla veritabanı adımını "ya hepsi ya hiçbiri" olarak çalıştırmak. Bilet satışında önce kalan kontenjan sayılıyor, sonra biletler kaydediliyor. `Serializable` seviyesinde bir işlem, iki gişe aynı anda son kalan yeri satmaya çalışırsa ikisinin birden başarılı olmasını engelliyor. Arada bir hata olursa hiçbir bilet kaydedilmiyor (`Commit` çağrılmadan çıkılırsa işlem geri alınıyor).

### Neden BiletServisi, BaseServis'ten türemedi?

Bilet "formu doldur, kaydet" mantığıyla eklenmiyor; satışın kendine özgü adımları var. BaseServis'teki genel `Ekle()` metodunun bilet için kullanılabilmesi bu kuralları atlatmak olurdu. **Kalıtımı her yerde değil, gerçekten "bir türüdür" ilişkisi olan yerde kullandım** demek, hocaya iyi bir tasarım cevabı.

### Şifre güvenliği

- Şifreler SHA-256 özeti olarak saklanıyor; özetten şifreye geri dönülemiyor.
- Yanlış kullanıcı adı da yanlış şifre de **aynı mesajı** veriyor ("Kullanıcı adı veya şifre hatalı"). Farklı mesaj verseydik, hangi kullanıcı adlarının var olduğu öğrenilebilirdi.
- `Oturum.AktifPersonel` → `private set`: dışarıdan değiştirilemez. Oturumu sadece `GirisServisi` açabilir (`internal`).

### Karşılaşılan bir sorun (rapor için örnek)

Bir commit'te `GirisServisi`, henüz eklenmemiş `GirisBasarisizException` sınıfını kullanıyordu ve proje derlenmiyordu. Hata Listesi'nden sebep bulundu, sınıf eklendi ve düzeltme ayrı bir commit olarak gönderildi.

---

## GÜN 6: Arayüz katmanı, giriş ekranı ve ana form

### Ne yaptık?

1. `SanatMerkezi.UI` (Windows Forms, .NET 10) projesi ve `DevExpress.Win.Design` paketi
2. `Program.cs`: Türkçe kültür, DevExpress teması, veritabanı hazırlığı, giriş → ana form akışı
3. `GirisForm`: kullanıcı adı ve şifre
4. `AnaForm`: Ribbon menü, sekmeli ekranlar, durum çubuğu
5. `AnaPanelForm`: karşılama ve veritabanından gelen 4 özet sayı
6. `Mesaj` yardımcısı: hataları türüne göre gösterme

### Katmanların uçtan uca bağlantısı

```
AnaPanelForm (UI)  →  MerkezServisi (Business)  →  Repository<Merkez> (DataAccess)  →  SQL Server
```
UI projesi **DataAccess'e referans vermiyor**, sadece Business ve Entities'e. Arayüz veritabanını hiç bilmiyor. Ana paneldeki sayılar görünüyorsa dört katmanın hepsi birlikte çalışıyor demektir.

### DevExpress bileşenleri (föy: "DevExpress zorunlu")

| Bileşen | Nerede | Ne işe yarıyor |
|---|---|---|
| `XtraForm` | Tüm formlar | Temaya uyumlu form |
| `RibbonForm`, `RibbonControl` | Ana form | Office tarzı şerit menü |
| `XtraTabbedMdiManager` | Ana form | Her ekran ayrı sekmede açılıyor |
| `RibbonStatusBar` | Ana form | Kullanıcı, veritabanı, tarih |
| `TextEdit`, `SimpleButton`, `LabelControl`, `PanelControl` | Giriş, ana panel | Form kontrolleri |
| `XtraMessageBox` | Mesaj yardımcısı | Temaya uyumlu mesaj kutuları |
| Tema: `WXI` | Program.cs | Windows 11 görünümü |

### Bu katmandaki OOP kavramları

| Kavram | Nerede | Anlatım |
|---|---|---|
| **Kalıtım** | `GirisForm : XtraForm`, `AnaForm : RibbonForm` | DevExpress'in hazır formlarından türetildi |
| **Generic metot + kısıtlar** | `FormAc<T>() where T : Form, new()` | Tek metotla her ekranı açıyor; aynı ekran açıksa ona geçiyor |
| **Tür desen eşleştirmesi (switch)** | `Mesaj.HataGoster` | Hatanın türüne göre farklı başlık ve simge. Özel türler önce, genel türler sonra |
| **Kapsülleme** | Formlardaki `private` kontroller | Form dışından metin kutularına erişilemiyor |
| **Delegeler / lambda** | `Dugme("Ana Panel", "Home", () => FormAc<AnaPanelForm>())` | Düğmenin ne yapacağı parametre olarak veriliyor |
| **try / catch / finally** | `GirisForm.BtnGiris_Click` | Hata olsa da imleç `finally`'de normale dönüyor |

### Neden formlar tasarımcıyla değil kodla?

Kontroller sürükle-bırak yerine kodla oluşturuldu. Böylece her kontrolün nerede oluşturulduğu ve ne yaptığı tek dosyada okunabiliyor, GitHub'daki değişiklikler de anlaşılır oluyor. (Visual Studio formu açarken tasarımcıyı gösterirse `F7` ile koda geçilir.)

### Hocanın sorabileceği sorular

**S: Program açılırken neler oluyor?**
C: Türkçe kültür ayarlanıyor, tema yükleniyor, `appsettings.json` kontrol ediliyor, `SistemServisi.VeritabaniniHazirla()` ile eksik migration'lar uygulanıyor (veritabanı yoksa oluşturuluyor ve örnek veriler yükleniyor), sonra giriş formu açılıyor. Giriş başarılıysa ana form.

**S: Aynı ekrana iki kez tıklayınca ne oluyor?**
C: `FormAc<T>` önce açık sekmelere bakıyor; o türde bir form açıksa yenisini açmak yerine ona geçiyor.

**S: Hatalar arayüzde nasıl gösteriliyor?**
C: Tüm formlar `Mesaj.HataGoster(ex)` çağırıyor. Bu metot istisnanın türüne bakıyor: doğrulama, kontenjan, giriş gibi kullanıcının düzeltebileceği hatalar sarı uyarı; beklenmeyen hatalar kırmızı hata olarak gösteriliyor. Ayrıca `Application.ThreadException` ile yakalanmamış hatalar da programı çökertmeden gösteriliyor.

---

## GÜN 7: Ortak liste/düzenleme formları, Merkez ve Sanatçı ekranları

### Ne yaptık?

1. `ListeFormuBase<T>`: tüm liste ekranlarının atası (tablo + Yeni/Düzenle/Sil/Yenile/Excel'e Aktar)
2. `DuzenlemeFormuBase<T>`: tüm ekleme/düzenleme pencerelerinin atası (hizalı alanlar + Kaydet/Vazgeç)
3. Merkezler ve Sanatçılar ekranları (CRUD: ekle, listele, güncelle, sil)
4. Ribbon simgeleri düzeltildi

### Föydeki karşılığı

- **"Veritabanı üzerinde ekle / listele / güncelle / sil (CRUD)"** → artık arayüzden yapılabiliyor
- **"(Opsiyonel) Basit bir raporlama veya dışa aktarma özelliği"** → her listede **Excel'e Aktar**
- **"Girdi doğrulama ve anlamlı hata mesajları"** → Business'taki kurallar artık ekranda görünüyor

### Projenin en güçlü OOP örneklerinden biri: generic temel formlar

```
XtraForm (DevExpress)
 ├── ListeFormuBase<T>  (abstract, where T : BaseEntity)
 │     ├── MerkezListeForm   : ListeFormuBase<Merkez>
 │     ├── SanatciListeForm  : ListeFormuBase<Sanatci>
 │     └── (8-9. günler: Eser, Sergi, Etkinlik, Ziyaretçi)
 └── DuzenlemeFormuBase<T> (abstract, where T : BaseEntity)
       ├── MerkezDuzenleForm  : DuzenlemeFormuBase<Merkez>
       └── SanatciDuzenleForm : DuzenlemeFormuBase<Sanatci>
```

**Anlatım:** "Her liste ekranında aynı düğmeler, aynı tablo ayarları, aynı silme onayı var. Bunları 6 ekranda tekrar yazmak yerine bir kez soyut generic bir formda yazdım. `MerkezListeForm` sadece dört şey söylüyor: hangi servis, hangi sütunlar, boş kayıt nasıl oluşur, hangi düzenleme formu açılır. Merkez ekranının tamamı 30 satır."

Bu, Business'taki `BaseServis<T>` ile aynı tasarım: **şablon metot deseni.** Adımlar (ör. Yeni → boş kayıt → form → kaydedildiyse listeyi yenile) atada sabit, ayrıntılar alt sınıflarda (`abstract` metotlar).

### Ekranlarda gösterebileceğin hata senaryoları (demo için)

| Ne yap | Ne olur | Hangi katman yakalıyor |
|---|---|---|
| Yeni Merkez → adı boş bırak → Kaydet | "Merkez adı boş bırakılamaz." | Business (`MerkezServisi.Dogrula`) |
| Yeni Merkez → adı "Sanat Merkezi Urla" yap → Kaydet | "... adında bir merkez zaten var." | Business (veritabanına bakarak) |
| Yeni Sanatçı → adı boş bırak → Kaydet | "Ad boş bırakılamaz." | Entities (`Kisi.Ad` property'si, **kapsülleme**) |
| Sanatçı → doğum 1900, ölüm 1850 | "Ölüm yılı doğum yılından önce olamaz." | Business (`SanatciServisi.Dogrula`) |
| Sanat Merkezi Urla'yı sil | "Bu merkeze bağlı sergi veya etkinlikler var..." | Veritabanı (Restrict) → Business (`IliskiliKayitException`) |
| Gustave Courbet'yi sil | "Bu sanatçının koleksiyonda kayıtlı eserleri var..." | Aynı |

Hata çıktığında pencere **kapanmıyor**; kullanıcı yazdıklarını kaybetmeden düzeltebiliyor.

### Diğer ayrıntılar

- **Düzenle'ye basınca kayıt veritabanından yeniden okunuyor** (`Servis.Getir(id)`), listedeki eski kopya kullanılmıyor. Başka bir ekranda değişmişse güncel hali gelir.
- **Kaydet tek düğme:** `Id == 0` ise yeni kayıt (`Ekle`), değilse `Guncelle`. EF Core, Id'yi kayıt sırasında veritabanından alıp nesneye yazıyor.
- **Arama kutusu ve filtre satırı** (GridControl'ün `OptionsFind`, `ShowAutoFilterRow` özellikleri): kod yazmadan her sütunda arama.
- **`AdSoyad` sütunu:** veritabanında yok (`[NotMapped]`), ama tablo onu da gösterebiliyor.

### Hocanın sorabileceği sorular

**S: Neden her ekran için ayrı form tasarlamadın?**
C: Liste ekranlarının %90'ı aynı. Ortak kısmı soyut generic bir temel forma koydum; her ekran sadece farkını yazıyor. Yeni bir tablo eklemek istesem bir servis ve iki küçük form sınıfı yazmam yeterli.

**S: `ListeFormuBase<T>` neden `abstract`?**
C: Tek başına bir anlamı yok: hangi tabloyu listeleyeceğini bilmiyor. `Servis`, `SutunlariOlustur` gibi üyeler `abstract` olduğu için alt sınıfın bunları doldurması zorunlu; unutulursa derleme hatası verir.

**S: Kontrolleri neden kodla oluşturdun, tasarımcı (designer) kullanmadın?**
C: Visual Studio tasarımcısı generic ve soyut temel formlardan türeyen formları açamıyor. Ortak temel form kullanmanın getirdiği kod tekrarı azalmasını tasarımcıya tercih ettim.

---

## GÜN 8: Eserler (kart görünümü) ve Sergiler (çoka-çok) ekranları

### Ne yaptık?

1. **Eserler ekranı:** görselli **kart görünümü** (DevExpress `TileView`) ve tablo görünümü arasında geçiş
2. **Eser penceresi:** sanatçı seçimi (`LookUpEdit`), durum seçimi (`ImageComboBoxEdit`), görsel yükleme (`PictureEdit`)
3. **Sergiler ekranı** ve **sergi penceresi:** merkez seçimi, tarih seçimi (`DateEdit`), kalıcı sergi seçeneği, **sergideki eserlerin işaretlenmesi** (`CheckedListBoxControl`)
4. Temel formlara iki genişletme: alt sınıfların kendi düğmesini ekleyebilmesi (`Dugme` artık `protected`) ve kayıttan sonra ek iş yapabilmesi (`virtual KayittanSonra`)

### Ekran tasarımıyla karşılaştırma (Koleksiyon ekranı)

| Tasarımda | Uygulamada |
|---|---|
| Görselli eser kartları | `TileView`: görsel, ad, sanatçı, yıl, durum |
| "Kart Görünümü / Liste Görünümü" düğmeleri | Aynı adlı iki düğme, aynı `GridControl`'ün iki görünümü |
| Arama kutusu ve filtreler | Arama kutusu iki görünümde de; tablo görünümünde sütun filtreleri |
| Eser detayı: ad, sanatçı, yıl, teknik, sergi | Düzenleme penceresi (+ envanter no, boyut, durum, görsel) |
| Yapay zeka ile sergi metni | `Aciklama` alanı hazır; düğme 11. günde eklenecek |

### Çoka-çok ilişki arayüzde nasıl yönetiliyor? (Hoca sorabilir)

Sergi penceresinin altında koleksiyondaki tüm eserler listeleniyor, sergide olanlar işaretli geliyor. **Kaydet**'e basınca:
1. Sergi kaydediliyor (`Ekle` ya da `Guncelle`). Yeni sergi ise bu adımda Id alıyor.
2. `KayittanSonra()` çalışıyor: işaretli eserlerin Id'leri `SergiServisi.EserleriAyarla(sergiId, idler)`'e gönderiliyor.
3. EF Core, sergiyi eserleriyle birlikte yükleyip listeyi değiştiriyor; ara tablo `SergiEserleri`'ne gereken `INSERT`/`DELETE` komutlarını kendisi üretiyor. Biz SQL yazmıyoruz.

`KayittanSonra` atada **boş bir `virtual` metot**; sadece ihtiyacı olan alt sınıf (Sergi) onu eziyor. `abstract` olsaydı her form onu yazmak zorunda kalırdı. **virtual ile abstract farkının projedeki somut örneği.**

### Görsel nasıl saklanıyor?

Kullanıcı "Görsel seç..." ile bir resim seçiyor, `File.ReadAllBytes` ile dosyanın baytları okunuyor ve `Eser.Gorsel` (`byte[]`) alanına, oradan da veritabanındaki `varbinary(max)` sütununa yazılıyor. Resim dosyası değil, içeriği saklanıyor; uygulama başka bilgisayara taşınsa da görseller kaybolmuyor. 5 MB sınırı `EserServisi.Dogrula`'da.

### Bu günün OOP noktaları

| Kavram | Nerede | Anlatım |
|---|---|---|
| **Çok biçimlilik (DevExpress tarafında)** | `SeciliKayit => (tablo.MainView as ColumnView)?.GetFocusedRow()` | `GridView` ve `TileView` farklı sınıflar ama ortak ataları `ColumnView`. Seçili kaydı okuyan kod, hangi görünümde olursak olalım aynı. |
| **virtual metot (kanca / hook)** | `DuzenlemeFormuBase.KayittanSonra` | Varsayılan hali boş; `SergiDuzenleForm` ezip eser bağlantılarını kaydediyor |
| **protected üye** | `Dugme(...)` | Alt sınıf (`EserListeForm`) kendi düğmelerini ekleyebiliyor, dışarıdan erişilemiyor |
| **static readonly** | `EserListeForm.GorselYok` | Yer tutucu resim bir kez çiziliyor, tüm kartlarda paylaşılıyor |
| **LINQ** | `lstEserler.Items.Cast<...>().Where(...).Select(...)` | İşaretli eserlerin Id'lerini tek satırda topluyor |

### Demo senaryoları

- **Eserler** → kart görünümünde 14 eser; **Liste Görünümü** ↔ **Kart Görünümü** geçişi
- Bir esere çift tıkla → **Görsel seç...** → bilgisayarından bir resim seç → Kaydet → kartta görünür
- **Yeni** → yıl: 1800, sanatçı: Nuri İyem (doğum 1915) → *"Eser yılı (1800), sanatçının doğum yılından (1915) önce olamaz."*
- **Sergiler** → "Lumina" → iki eser işaretli; birkaç eser daha işaretle → Kaydet → tekrar aç, işaretler korunmuş
- Yeni sergi → bitiş tarihini başlangıçtan önceye al → *"Bitiş tarihi başlangıç tarihinden önce olamaz."*
- "Kalıcı sergi" kutusunu işaretle → bitiş tarihi kutusu kapanır; listede "Kalıcı sergi" yazar
- "Lumina"yı silmeye çalış → *"Bu sergiye bağlı etkinlikler var..."*

---

## GÜN 8 (ek): Türkçeleştirme ve simgeler

- **`TurkceYerellestirme`**: DevExpress'in kendi yazıları (arama kutusu, Evet/Hayır, görsel menüsü, tarih seçici) Türkçe. DevExpress'in `GridLocalizer` ve `Localizer` sınıflarından **türetip** `GetLocalizedString` metodunu **ezdik**; değiştirmediğimiz metinler için `base.GetLocalizedString(id)` ile atanın metnine dönüyoruz. Hazır bir kütüphane üzerinde kalıtım + override örneği.
- **Ribbon simgeleri**: DevExpress'in SVG simge kütüphanesinden (`ImageResourceCache.Default.GetSvgImage(...)`). SVG simgeler her ekran ölçeğinde keskin.
- **Karşılaşılan sorun (rapor için):** "dosya kopyalanamadı" derleme hataları, uygulama açıkken yeniden derlemeye çalışmaktan kaynaklanıyordu. Çözüm: derlemeden önce çalışan uygulamayı kapatmak.

---

## GÜN 9: Etkinlikler ve Ziyaretçiler

### Ne yaptık?

1. **Etkinlikler ekranı:** tarihe göre sıralı liste, "Satılan / Kontenjan" ve "Kalan Yer" sütunları, kontenjanı dolu etkinlikler **kırmızı**, "Sadece Yaklaşanlar / Tümü" filtresi
2. **Etkinlik penceresi:** tür, merkez, isteğe bağlı sergi (X düğmesiyle kaldırılabiliyor), tarih + saat, süre, kontenjan, ücret
3. **Ziyaretçiler ekranı:** öğrenci/müzekart/bülten bilgileri, aldığı bilet sayısı ve çok biçimli **"Özet"** sütunu
4. **Entities'e hesaplanan özellikler:** `Etkinlik.TurMetni`, `SatilanBilet`, `KalanYer`, `DolulukMetni`; `Ziyaretci.BiletSayisi` (veritabanında sütunları yok, yeni migration gerekmedi)

### Çok biçimliliği arayüzde göstermek: "Özet" sütunu

Ziyaretçiler listesindeki son sütun veritabanında yok. Her satır çizilirken şu kod çalışıyor:

```csharp
if (e.Row is Kisi kisi)
    e.Value = kisi.BilgiOzeti();
```

Değişkenin türü `Kisi` (soyut sınıf), ama nesne `Ziyaretci`. Bu yüzden `Ziyaretci`'nin ezdiği (override) hali çalışıyor ve "Elif Kaya - Öğrenci" yazıyor. Sanatçı için aynı metot "Gustave Courbet (1819-1877) - Fransız" döndürürdü.

**Sunumda:** "1. günde yazdığım soyut `BilgiOzeti` metodunun çalıştığını burada görebilirsiniz" diyerek bu sütunu göster.

### Koşullu biçimlendirme (DevExpress)

```csharp
gorunum.FormatRules.Add(new GridFormatRule
{
    Column = kalan, ApplyToRow = true,
    Rule = new FormatConditionRuleExpression { Expression = "[KalanYer] <= 0", PredefinedName = "Red Text" }
});
```
Kalan yeri 0 olan etkinliğin satırı kırmızı. Örnek veride **"Aileyle Keşif: Renklerin Sesi" (27 Aralık)** 8/8 dolu, bu yüzden kırmızı görünüyor.

### Neden satılan bilet sayısı bir hesaplanan özellik?

`SatilanBilet => Biletler?.Count ?? 0`. Veritabanında ayrı bir "satılan" sütunu tutsaydık, her satış ve iptalde onu da güncellemek gerekirdi; unutulursa veri tutarsızlaşırdı. Bunun yerine her zaman gerçek biletlerden sayılıyor. (Listeleme sırasında `EtkinlikServisi` biletleri de getiriyor: `Include(e => e.Biletler)`.)

### Demo senaryoları

- **Etkinlikler** → 18 yaklaşan etkinlik; "Renklerin Sesi" satırı kırmızı, "8 / 8"
- **Tümü** → 24 etkinliğin hepsi (5–6 Aralık'takiler de)
- **Yeni** etkinlik → tarihi dün yap → *"Yeni etkinliğin tarihi geçmişte olamaz."*
- Yeni etkinlik → merkez: Sanat Merkezi Urla, sergi: Lumina (Mistral'de) → *"Seçilen sergi, etkinliğin merkezinde değil."*
- "Renklerin Sesi"ni aç → kontenjanı 5 yap → *"Bu etkinliğe 8 bilet satılmış; kontenjan 8'den az olamaz."*
- **Ziyaretçiler** → "Özet" sütunu; **Yeni** → telefon ve e-posta boş → *"Telefon veya e-posta bilgilerinden en az biri girilmelidir."*
- Ziyaretçi → e-posta "abc" → *"E-posta adresi geçerli değil"* (Regex)
- Bileti olan bir ziyaretçiyi sil → *"Bu ziyaretçiye satılmış biletler var..."*

---

## GÜN 10: Gişe (bilet satış) ekranı

### Ne yaptık?

Ekim tasarımındaki gişe ekranının çalışan hali:
- **Sol:** yaklaşan etkinlikler (doluluk, kalan yer; dolu olanlar kırmızı)
- **Sağ:** bilet kesme paneli: ziyaretçi arama (`SearchLookUpEdit`), **yeni ziyaretçi kaydı**, bilet türü (Tam / Öğrenci / Müzekart), adet, **anlık toplam tutar**, **Bileti Kes**
- **Alt:** son 50 satış ve **seçili bileti iptal et**

### Sunumda canlı demo için senaryo (≈2 dakika)

1. **Bilet Satışı**'nı aç. Solda "Rehberli Sergi Turu" (Göztepe) seç.
2. Ziyaretçi kutusuna "Elif" yaz, **Elif Kaya**'yı seç → bilet türü kendiliğinden **Öğrenci** olur (öğrenci olarak kayıtlı).
3. Adeti 2 yap → toplam **₺400,00**. Altında: *"2 × Öğrenci bilet: 200,00 ₺ (OgrenciBilet.FiyatHesapla() ile hesaplandı)"*.
   **Anlat:** "Fiyatı if/else ile hesaplamıyorum. Fabrika seçilen türe göre bir `OgrenciBilet` nesnesi üretiyor, `FiyatHesapla` o sınıfın kuralıyla çalışıyor. Ekranda çalışan sınıfın adını bile görebiliyoruz."
4. Türü **Tam** yap → toplam ₺800 olur. Sonra türü tekrar **Öğrenci** yap.
5. **Bileti Kes** → "2 adet öğrenci bilet kesildi". Satılan sayısı arttı, son satışlarda iki satır.
6. **Can Yıldız**'ı seç (öğrenci değil), türü elle **Öğrenci** yap → Bileti Kes → *"Can Yıldız öğrenci olarak kayıtlı değil; öğrenci bileti satılamaz."* (`DogrulamaException`)
7. Kırmızı satırdaki **"Aileyle Keşif: Renklerin Sesi"**'ni seç → Bileti Kes → *"... etkinliğinin kontenjanı dolu (8/8). Bilet satılamaz."* (`KontenjanDoluException`, uyarının başlığı "Kontenjan Dolu")
8. Alttaki listeden az önce satılan bir bileti seç → **Seçili bileti iptal et** → doluluk geri düşer.

### Bu ekranda hangi kavramlar var?

| Ne | Nerede | Anlatım |
|---|---|---|
| **Çok biçimlilik** | `ToplamiGuncelle()` | `BiletFabrikasi.Olustur(tur)` + `FiyatHesapla()`. `ornek.GetType().Name` gerçek türü gösteriyor. |
| **Çok biçimlilik (abstract property)** | Son satışlardaki "Tür" sütunu | `Bilet.TurAdi` soyut; her satırda nesnenin kendi sınıfı "Tam", "Öğrenci", "Müzekart" yazıyor |
| **virtual metot ezme** | Müzekart seçince açıklama | `MuzeKartBilet.BiletAciklamasi()` ezildiği için "Ücretsiz" yazıyor |
| **Özel istisnalar** | Bileti Kes | `KontenjanDoluException`, `DogrulamaException` → `Mesaj.HataGoster` türüne göre farklı başlıkla gösteriyor |
| **Transaction** | `BiletServisi.BiletSat` | Kontenjan sayımı ve kayıt tek işlemde; iki gişe aynı anda son yeri satamaz |
| **Kod tekrarından kaçınma** | Yeni ziyaretçi düğmesi | 9. günde yazılan `ZiyaretciDuzenleForm` burada da kullanılıyor |
| **Katman ayrımı** | Tüm form | Form kural bilmiyor; seçimleri toplayıp `BiletServisi`'ni çağırıyor |

### Hocanın sorabileceği sorular

**S: Kontenjan kontrolünü neden formda değil serviste yaptın? Formda "Bileti Kes" düğmesini kapatabilirdin.**
C: Formda kapatsaydım bile, aynı anda başka bir gişede son yer satılabilirdi; form eski bilgiyle çalışıyor olurdu. Kontrolün veritabanındaki güncel sayıya bakılarak, kayıtla aynı işlem (transaction) içinde yapılması gerekiyor. Bu da Business katmanının işi.

**S: Ziyaretçi seçince bilet türü neden değişiyor?**
C: Kullanıcıya kolaylık: öğrenci olarak kayıtlı ziyaretçiye öğrenci bileti öneriliyor. Ama bu sadece öneri; asıl kural (öğrenci olmayana öğrenci bileti satılamaz) yine serviste.


---

## GÜN 11 — Yapay Zeka: Sergi Metni Üretici (Gemini API)

### Ne yaptık?
Föyün zorunlu yapay zeka maddesi (+10 puan). Eser düzenleme penceresine **"Yapay zeka ile sergi metni üret"** düğmesi ekledik. Düğmeye basınca eserin bilgileri Google Gemini'ye gönderiliyor ve sergi salonunda eserin yanına asılacak kısa bir tanıtım metni (duvar etiketi) geri geliyor. Metin "Açıklama" kutusuna yazılıyor; kullanıcı beğenmezse düzeltip öyle kaydediyor.

### Yeni dosyalar (hepsi Business katmanında, `YapayZeka` klasörü)

| Dosya | İçinde ne var |
|---|---|
| `IYapayZekaServisi.cs` | **Arayüz**: `MetinUretAsync(istem)`, `HazirMi`, `SaglayiciAdi`. Ayrıca `YapayZekaException` (özel istisna, `SanatMerkeziException`'dan türüyor) |
| `GeminiServisi.cs` | Arayüzün Gemini uygulaması. `HttpClient` ile POST isteği, `x-goog-api-key` başlığı, JSON yanıttan metni çıkarma, HTTP hata kodlarını Türkçe mesaja çevirme |
| `SergiMetniServisi.cs` | Eser bilgilerinden **istem (prompt)** hazırlıyor ve yapay zeka servisini çağırıyor |

Değişen: `EserFormlari.cs` (düğme + `SergiMetniUret` metodu), `Mesaj.cs` (yapay zeka hatası "Yapay Zeka" başlığıyla gösteriliyor), `appsettings.example.json` (`YapayZeka` bölümü), README.

### API anahtarı nerede? (Güvenlik — föyde açıkça isteniyor)
- Anahtarı **Google AI Studio**'dan (aistudio.google.com/apikey) kendi Google hesabımla ücretsiz aldım.
- Anahtar **sadece** bilgisayarımdaki `appsettings.json` dosyasında. Bu dosya `.gitignore`'da, GitHub'a hiç gitmedi.
- GitHub'daki `appsettings.example.json` şablonunda `"ApiAnahtari": ""` boş duruyor.
- Kod anahtarı `UygulamaAyarlari.Oku("YapayZeka", "ApiAnahtari")` ile okuyor; bağlantı cümlesinde kullandığımız yöntemin aynısı.

### İstek nasıl gidiyor? (Hoca "nasıl çalışıyor" derse)
```
POST https://generativelanguage.googleapis.com/v1beta/models/gemini-3.8-flash:generateContent
Başlık:  x-goog-api-key: <anahtar>
Gövde:   { "contents": [ { "parts": [ { "text": "<istem>" } ] } ] }

Yanıt:   { "candidates": [ { "content": { "parts": [ { "text": "<üretilen metin>" } ] } } ] }
```
Hazır bir Gemini kütüphanesi (NuGet paketi) kullanmadım; .NET'in kendi `HttpClient`'ı ve `System.Text.Json` ile REST çağrısını kendim yaptım. Böylece isteğin ve yanıtın yapısını tam olarak gösterebiliyorum.

### İstem (prompt) — yapay zekaya ne söylüyoruz?
`SergiMetniServisi.IstemHazirla()`:
- **Rol:** "Bir sanat müzesinde küratörsün."
- **Görev:** Eserin yanına asılacak kısa tanıtım metni yaz.
- **Kurallar:** Türkçe, 70–110 kelime, tek paragraf, ziyaretçiye hitap eden sade dil; **emin olmadığın ayrıntıyı uydurma**; başlık/madde işareti kullanma.
- **Veriler:** Eser adı, sanatçı (`Sanatci.BilgiOzeti()` ile, ör. Courbet için doğum-ölüm yılı ve uyruğu), yıl, teknik, boyut. Boş olanlar gönderilmiyor.

**Anlat:** "Yapay zekanın uydurma eğilimi (halüsinasyon) var. Bunu azaltmak için ona sadece elimizdeki bilgileri verip 'emin olmadığın şeyi yazma' dedim. Yine de metin otomatik kaydedilmiyor; kullanıcı okuyup onaylıyor."

### Bu özellikte hangi kavramlar var?

| Kavram | Nerede | Anlatım |
|---|---|---|
| **Arayüz (interface)** | `IYapayZekaServisi` | Uygulama "hangi yapay zeka" olduğunu bilmiyor. Yarın OpenAI'a geçersem sadece yeni bir sınıf yazarım, form ve `SergiMetniServisi` değişmez |
| **Bağımlılık enjeksiyonu** | `SergiMetniServisi(IYapayZekaServisi yapayZeka)` | Servis yapay zekayı kendisi seçmiyor, yapıcıdan alıyor. Varsayılan yapıcı `new GeminiServisi()` veriyor |
| **Kalıtım / özel istisna** | `YapayZekaException : SanatMerkeziException` | Hata türüne göre anlaşılır mesaj: anahtar yok, geçersiz, kota doldu (429), model bulunamadı (404), internet yok, 60 sn zaman aşımı |
| **Asenkron programlama** | `async/await`, `MetinUretAsync` | İstek birkaç saniye sürüyor. `await` sayesinde pencere donmuyor; düğme "Üretiliyor..." olup kapanıyor, bitince açılıyor (`finally`) |
| **Kapsülleme** | `GeminiServisi` | Anahtar, model ve adres `private`; dışarıya sadece `MetinUretAsync` açık |
| **Katman ayrımı** | Tüm özellik | HTTP ve JSON işleri Business'ta; form sadece düğmeyi ve metin kutusunu yönetiyor |

### Ekranda gösterim (sunum sırasında)
1. **Eserler**'i aç, **"Karda Geyikler"** (Courbet) ya da başka bir eseri çift tıkla.
2. Açıklama doluysa **"Yapay zeka ile sergi metni üret"** → "Mevcut metin değiştirilecek, devam?" → **Evet**.
3. Düğme "Üretiliyor..." olur, birkaç saniye sonra açıklama kutusu yeni metinle dolar.
4. Metni biraz düzelt → **Kaydet**.
5. **Hata gösterimi (isteğe bağlı):** `appsettings.json`'da anahtarı geçici olarak bozarsan uygulama "API anahtarı geçersiz" uyarısını "Yapay Zeka" başlığıyla gösterir; çökmez.

### Hocanın sorabileceği sorular

**S: API anahtarın nerede, GitHub'da görünüyor mu?**
C: Hayır. Sadece bilgisayarımdaki `appsettings.json`'da; o dosya `.gitignore`'da. Depoda sadece boş şablon var. Kod anahtarı çalışırken dosyadan okuyor.

**S: Neden hazır bir kütüphane kullanmadın?**
C: İstek tek bir POST çağrısı; `HttpClient` yeterli. Ayrıca bu şekilde isteğin JSON yapısını ve hata kodlarını kendim ele alabildim.

**S: `HttpClient` neden `static`?**
C: Her istekte yeni `HttpClient` oluşturmak bağlantı kaynaklarını tüketebiliyor; Microsoft'un önerisi tek bir nesneyi paylaşmak.

**S: Yapay zeka yanlış bilgi yazarsa?**
C: İstemde "emin olmadığın ayrıntıyı uydurma" diyorum ve sadece elimizdeki bilgiyi veriyorum. Ayrıca metin otomatik kaydedilmiyor; kullanıcı okuyup düzeltip kaydediyor. Son karar insanda.

**S: İnternet yoksa ne olur?**
C: `HttpRequestException` yakalanıp `YapayZekaException`'a çevriliyor: "Yapay zeka servisine bağlanılamadı. İnternet bağlantınızı kontrol edin." Uygulamanın geri kalanı normal çalışıyor.

**S: Başka bir yapay zekaya geçmek ne kadar zor?**
C: `IYapayZekaServisi`'ni uygulayan yeni bir sınıf yazmak yeterli. `SergiMetniServisi` ve form değişmiyor. Sadece model değiştirmek içinse kod bile gerekmiyor: `appsettings.json`'daki `"Model"` değerini değiştirmek yeterli.

**S: Sunucu meşgul olursa (HTTP 503) ne oluyor?**
C: İlk denemede gerçekten 503 aldık: Google'ın sunucusu o an yoğundu. Bunun üzerine `GeminiServisi`'ne **yeniden deneme** ekledim: 503 veya 500 gelirse 2 sn, sonra 4 sn bekleyip toplam 3 kez deniyor. Yine olmazsa "sunucu çok yoğun, biraz sonra deneyin ya da modeli değiştirin" uyarısı çıkıyor. 400/403 gibi kalıcı hatalarda tekrar denemiyor, çünkü tekrar denemek sonucu değiştirmez.


---

## GÜN 12 — AI Asistan (Etkinlik Önerisi) ve Raporlar (Excel / PDF)

### 1) AI Asistan: kişiye özel etkinlik önerisi

**Ne yapıyor?** Gişe görevlisi bir ziyaretçi seçip **"Yapay zekaya sor"**'a basıyor. Yapay zeka, ziyaretçinin geçmişine ve profiline bakıp önümüzdeki günlerdeki etkinliklerden **en uygun 3 tanesini gerekçesiyle** öneriyor. Görevli bir öneriyi seçip **"Seçili etkinliğe bilet kes →"** derse Gişe ekranı, etkinlik ve ziyaretçi seçili halde açılıyor.

**Yapay zekaya ne gidiyor?** (`EtkinlikOneriServisi.IstemHazirla`)
- Ziyaretçi profili: öğrenci mi, müzekartı var mı, bülten abonesi mi
- Daha önce bilet aldığı etkinlikler (ad, tür, merkez, tarih)
- **Aday etkinlikler**: gelecekte olan, boş yeri olan, ziyaretçinin zaten bileti olmayan en yakın 25 etkinlik. Her biri **numaralı**: `[1] 19.12.2026 Cmt 11:00 | Atölye | ... | kalan 15 yer`
- **Gönderilmeyenler:** ad, soyad, telefon, e-posta. Öneri için gerekmiyor (kişisel verilerin korunması). Ekranda da yazıyor.

**Yanıt neden JSON?**
Sergi metninde (11. gün) yanıt düz metindi; kullanıcı okuyordu. Burada yanıtı **program** okuyup tabloya koyuyor, o yüzden düzenli bir biçim gerekiyor:
```json
{ "oneriler": [ { "no": 3, "neden": "..." }, ... ], "genelYorum": "..." }
```
Gemini'ye `generationConfig.responseMimeType = "application/json"` gönderiyoruz, böylece yanıt geçerli JSON geliyor. Bunun için `IYapayZekaServisi.MetinUretAsync`'e `jsonYanit` parametresi eklendi.

**Yapay zeka uydurursa?**
Yapay zeka etkinlik adı değil **numara** döndürüyor. Program numarayı kendi listesinde arıyor (`YanitiCozumle`): listede olmayan ya da tekrar eden numara **atlanıyor**. Yani yapay zekanın olmayan bir etkinlik önermesi mümkün değil.

**Fiyat:** Önerilen her etkinliğin fiyatı ziyaretçiye göre hesaplanıyor. Öğrenciyse `OgrenciBilet`, müzekartı varsa `MuzeKartBilet` nesnesi fabrikadan üretiliyor, `FiyatHesapla()` çağrılıyor (**çok biçimlilik**, Gişe'deki ile aynı mantık).

**Gişe'ye geçiş:** `AnaForm.FormAc<T>()` artık açtığı formu döndürüyor: `FormAc<GiseForm>().Hazirla(etkinlikId, ziyaretciId)`. Gişe açık değilse açılıyor, açıksa öne geliyor; etkinlik ve ziyaretçi seçiliyor, bilet türü kendiliğinden seçiliyor.

#### Ekranda gösterim
1. Şeritte **AI Asistan** → ziyaretçi: **Elif Kaya**.
2. Solda: "Elif Kaya - Öğrenci, Toplam 7 bilet" ve geçmiş (Renk Söyleşileri, çocuk atölyeleri).
3. **Yapay zekaya sor** → 3 öneri, öğrenci fiyatıyla, her birinin yanında "Neden bu etkinlik?" ve altta asistanın notu.
   **Anlat:** "Asistan aynı etkinliği tekrar önermedi; renk ilgisini pratiğe döken bir atölye ve rehberli turlar önerdi. Fiyatlar öğrenci indirimiyle hesaplandı."
4. Bir öneri seç → **Seçili etkinliğe bilet kes →** → Gişe hazır açılıyor.

### 2) Raporlar: Excel ve PDF

| Ne | Nerede |
|---|---|
| **PDF'e Aktar** düğmesi | Tüm liste ekranlarında (Excel'in yanında) |
| **Satış Raporu** ekranı | Şeritte **Raporlar → Satış Raporu** |
| Ortak aktarma kodu | `Yardimcilar/DisaAktarma.cs` (`Excel`, `Pdf`) |

**Satış Raporu** (`RaporServisi.SatisOzeti` + `SatisRaporuForm`):
- Tarih aralığı seçiliyor (varsayılan: son 30 gün).
- Biletler etkinliğe göre gruplanıyor (**LINQ GroupBy**). Her etkinlik için Tam / Öğrenci / Müzekart adedi (`b is OgrenciBilet` ile, kalıtım hiyerarşisi sayesinde), toplam bilet, **doluluk %** ve **ciro**.
- Tablo **merkeze göre gruplu**; grup başlığında merkez toplamı, en altta genel toplam (DevExpress summary).
- Bitiş tarihi başlangıçtan önceyse `DogrulamaException`.

**PDF:** `PrintableComponentLink` ile yatay sayfa; üstte "Sanat Merkezi Otomasyonu - Satış Raporu ..." başlığı ve oluşturulma zamanı, altta "Sayfa 1 / 2". Kaydettikten sonra "Şimdi açılsın mı?" diye soruyor.

**Kod tekrarından kaçınma:** Excel/PDF kodu tek bir statik sınıfta. Liste ekranları (generic `ListeFormuBase<T>` sayesinde 6 ekranın hepsi) ve Satış Raporu aynı metotları çağırıyor. Dosya başka programda açıksa (`IOException`) anlaşılır bir uyarı veriyor.

### Hocanın sorabileceği sorular

**S: Yapay zeka var olmayan bir etkinlik önerirse?**
C: Edemez. Ona etkinlikleri numaralı listeyle veriyorum ve sadece numara döndürmesini istiyorum. Program numarayı kendi listesinde arıyor; listede yoksa o öneriyi atlıyor. Hiç geçerli öneri yoksa "tekrar deneyin" uyarısı çıkıyor.

**S: Ziyaretçinin kişisel bilgileri yapay zekaya gidiyor mu?**
C: Hayır. Ad, telefon ve e-posta gönderilmiyor; sadece öğrenci/müzekart bilgisi ve geçmiş etkinlik adları gidiyor. Öneri için bu kadarı yeterli.

**S: Aynı arayüzü iki farklı iş için nasıl kullandın?**
C: `IYapayZekaServisi` tek; sergi metni düz metin istiyor, etkinlik önerisi `jsonYanit: true` ile JSON istiyor. İki servis de (`SergiMetniServisi`, `EtkinlikOneriServisi`) yapay zekayı yapıcıdan alıyor (bağımlılık enjeksiyonu).

**S: Rapordaki toplamları sen mi hesaplıyorsun?**
C: Etkinlik başına adet ve ciroyu `RaporServisi` LINQ ile hesaplıyor. Merkez ve genel toplamları DevExpress tablosunun özet (summary) özelliği hesaplıyor; Excel ve PDF'e de geçiyor.

---

## GÜN 13 — Ana Panel (Grafikler) ve Birim Testleri

### 1) Ana Panel

Uygulama açılınca gelen ekran. Sunuma bu ekranla başlamak iyi olur: bütün sistemin özeti tek bakışta görünüyor.

| Bölüm | Ne gösteriyor | Nasıl hesaplanıyor |
|---|---|---|
| 6 özet kutusu | Merkez, eser, açık sergi, yaklaşan etkinlik, son 30 gün bilet ve ciro | `Count`, `Sum`; açık sergi `Sergi.AktifMi` (hesaplanan özellik) ile |
| Günlük bilet satışı | Son 14 günün çubuk grafiği | Biletler `SatisTarihi.Date`'e göre `GroupBy`; satış olmayan günler de 0 olarak eklenir |
| Bilet türleri | Halka grafik, yüzdeleriyle | `GroupBy(b => b.TurAdi)`. `TurAdi` her alt sınıfta farklı (**çok biçimlilik**) |
| Merkezlere göre ciro | Yatay çubuk | `GroupBy(merkez)` + `Sum(Fiyat)` |
| Yaklaşan etkinlikler | Doluluk ilerleme çubuğu (%) | `SatilanBilet * 100 / Kontenjan` |

**Katman ayrımı:** Bütün veri `PanelServisi.Hazirla()`'dan tek bir nesne (`PanelOzeti`) olarak geliyor, **tek** veritabanı bağlantısıyla. Form hiçbir hesap yapmıyor; sadece kutulara, grafiklere ve tabloya dağıtıyor.

**Grafikler:** DevExpress `ChartControl`. Her grafik bir `Series` (veri serisi); `ViewType.Bar`, `ViewType.Doughnut`. Veri `DataSource` ile bağlanıyor, `ArgumentDataMember` (X) ve `ValueDataMembers` (Y) alan adlarını söylüyor.

**Anlat:** "5 Aralık'taki büyük çubuk örnek verilerden geliyor. Gişe'de bilet satıp Yenile'ye basarsam bugünün çubuğu ve sağ üstteki ciro anında artıyor."

### 2) Birim testleri (`SanatMerkezi.Tests`, xUnit, 41 test)

**Birim testi nedir?** Kodun küçük bir parçasını (bir metot, bir kural) otomatik deneyen kod. "Öğrenci bileti 400 ₺'lik etkinlikte 200 ₺ olmalı" gibi bir beklentiyi yazıyorum; Test Gezgini'nde tek tuşla hepsi çalışıyor. Bir değişiklik bir kuralı bozarsa test kırmızı olur.

| Dosya | Örnek testler |
|---|---|
| `VarlikTestleri` | `FiyatHesapla_HerTurKendiKuraliylaHesaplar` (değişken türü `Bilet`, çalışan metot nesneye göre değişiyor: **çok biçimlilik**), `Etkinlik_NegatifKontenjanKabulEtmez` (**kapsülleme**), `BilgiOzeti_HerKisiTurundeFarkliCalisir` (**soyut metot**) |
| `IsKuraliTestleri` | E-posta/telefon doğrulama (`[Theory]` ile birçok örnek), `Sifre_Sha256IleHashlenir`, rapor tarih kontrolü |
| `YapayZekaTestleri` | `Oneri_ListedeOlmayanVeTekrarEdenNumaralarAtlanir`, `Oneri_IstemdeKisiselBilgiYoktur`, `SergiMetni_YapayZekaninYanitiniDondurur...` |

**`[Fact]` ve `[Theory]`:** `[Fact]` tek bir durum. `[Theory]` + `[InlineData]` aynı testi farklı verilerle tekrar çalıştırıyor (ör. 6 farklı e-posta adresi). Her test 3 adım: **Hazırla – Çalıştır – Doğrula** (Arrange – Act – Assert).

**Sahte yapay zeka (`SahteYapayZeka`):** Projenin en güzel test örneği.
- `SergiMetniServisi` yapay zekayı yapıcıdan `IYapayZekaServisi` olarak alıyor (**bağımlılık enjeksiyonu**).
- Testte gerçek Gemini yerine bu arayüzü uygulayan, internete çıkmayan, sabit yanıt döndüren bir sınıf veriyorum.
- Sonuç: testler ücretsiz, hızlı, internet olmadan ve her seferinde aynı sonuçla çalışıyor. Ayrıca sahte sınıf kendisine gönderilen istemi saklıyor; "istemde eser adı var mı, kişisel bilgi yok mu" diye kontrol edebiliyorum.

**Neden veritabanı testleri yok?** Birim testleri hızlı ve bağımsız olmalı. Veritabanına giden akışlar (kayıt, bilet satışı, rapor) `docs/TEST_SENARYOLARI.md`'deki elle test senaryolarıyla deneniyor.

#### Ekranda gösterim
1. Visual Studio → **Test → Test Gezgini** → **Tümünü Çalıştır** → 41 yeşil.
2. `OgrenciBilet.IndirimOrani`'nı geçici olarak `0.40m` yap → testleri çalıştır → fiyat testleri **kırmızı** olur. Geri al → yeşil.
   **Anlat:** "Biri yanlışlıkla indirim oranını değiştirirse testler hemen yakalıyor."

### Hocanın sorabileceği sorular

**S: Gerçek yapay zekayı test etmeden yapay zeka özelliğini nasıl test ettin?**
C: Yapay zekanın kendisini değil, **benim kodumu** test ediyorum: istemi doğru hazırlıyor muyum, gelen yanıtı doğru çözümlüyor muyum, hatalı yanıtta doğru hatayı veriyor muyum. Bunun için arayüzü uygulayan sahte bir sınıf kullandım. Gerçek bağlantıyı ise elle denedim (test senaryoları Y1–Y7).

**S: Ana Panel'deki sayılar nereden geliyor, formda mı hesaplanıyor?**
C: Hayır, `PanelServisi`'nde LINQ ile hesaplanıyor; form sadece gösteriyor. Aynı veriyi başka bir ekranda göstermek istesem servisi tekrar kullanırım.
