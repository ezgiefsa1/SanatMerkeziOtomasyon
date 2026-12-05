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
