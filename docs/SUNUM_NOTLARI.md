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
