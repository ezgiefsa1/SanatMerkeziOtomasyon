# Sanat Merkezi Otomasyon Sistemi

Birden fazla şubesi olan bir sanat kurumunun **sergilerini, eser koleksiyonunu, etkinliklerini, ziyaretçilerini ve bilet satışlarını** yöneten, **yapay zeka destekli** bir Windows masaüstü uygulamasıdır.

*Nesne Tabanlı Programlama dersi dönem projesi.*

![Ana Panel](docs/gorseller/ana_panel.png)

## İçindekiler

- [Özellikler](#özellikler)
- [Kullanılan Teknolojiler](#kullanılan-teknolojiler)
- [Kurulum](#kurulum)
- [Ekran Görüntüleri](#ekran-görüntüleri)
- [Proje Yapısı (Katmanlı Mimari)](#proje-yapısı-katmanlı-mimari)
- [Veritabanı (ER Diyagramı)](#veritabanı-er-diyagramı)
- [Nesne Tabanlı Programlama Kavramları](#nesne-tabanlı-programlama-kavramları)
- [Yapay Zeka Özellikleri](#yapay-zeka-özellikleri)
- [Raporlar ve Dışa Aktarma](#raporlar-ve-dışa-aktarma)
- [Testler](#testler)
- [Güvenlik](#güvenlik)
- [Proje Gereksinimlerinin Karşılanması](#proje-gereksinimlerinin-karşılanması)
- [Veri Kaynağı ve Yapay Zeka Kullanımı](#veri-kaynağı-ve-yapay-zeka-kullanımı)

## Özellikler

- **Personel girişi:** SHA-256 ile özetlenmiş şifreler, Yönetici / Gişe Görevlisi rolleri
- **Ana Panel:** 6 özet kutusu, günlük satış, bilet türü ve merkez cirosu grafikleri, yaklaşan etkinliklerin doluluk çubukları
- **Kayıt yönetimi (ekleme, listeleme, güncelleme, silme):** Merkez, Sanatçı, Eser, Sergi, Etkinlik, Ziyaretçi
  - Eserler kart görünümünde, görselleriyle
  - Sergilere çoka-çok eser seçimi
  - Etkinliklerde doluluk takibi, dolu etkinlikler kırmızı
  - Arama, filtreleme, sıralama, gruplama
- **Gişe:** bilet satışı, bilet türüne göre anlık fiyat, kontenjan kontrolü, iptal
- **Yapay zeka (Google Gemini):**
  - Eserler için sergi tanıtım metni üretme
  - **AI Asistan:** ziyaretçiye geçmişine göre kişiye özel etkinlik önerisi
- **Raporlar:** merkeze göre gruplu, toplamlı satış raporu; tüm listelerde Excel ve PDF çıktısı
- **Doğrulama:** her kayıtta anlaşılır Türkçe hata mesajları, ilişkili kayıtların silinmesine karşı koruma
- **Birim testleri:** xUnit ile 41 otomatik test

## Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Dil / Platform | C# / .NET 10 |
| Arayüz | Windows Forms + **DevExpress 26.1** (Ribbon, Grid, TileView, LayoutControl, ChartControl, XtraPrinting) |
| Veritabanı | Microsoft SQL Server (LocalDB) |
| Veri erişimi | Entity Framework Core 10 (Code First, Migrations) |
| Yapay zeka | Google Gemini API (REST, `HttpClient`, `System.Text.Json`) |
| Test | xUnit |
| Sürüm kontrolü | Git & GitHub |

## Kurulum

**Gerekenler:** Visual Studio 2026 (.NET masaüstü geliştirme iş yükü), SQL Server LocalDB, DevExpress 26.1 WinForms ([30 günlük deneme](https://www.devexpress.com/products/try/)).

1. Depoyu klonlayın ve `SanatMerkeziOtomasyon.slnx` dosyasını Visual Studio ile açın.
2. Çözüm klasöründeki `appsettings.example.json` dosyasını **`appsettings.json`** adıyla kopyalayın ve bağlantı cümlesini yazın. Yerel LocalDB için:
   ```
   Server=(localdb)\\MSSQLLocalDB;Database=SanatMerkeziDb;Trusted_Connection=True;TrustServerCertificate=True
   ```
   > `appsettings.json` gizli bilgiler içerdiği için `.gitignore` ile depodan hariç tutulmuştur.
3. **(Yapay zeka özellikleri için)** [Google AI Studio](https://aistudio.google.com/apikey)'dan ücretsiz bir Gemini API anahtarı alın ve `appsettings.json` içindeki `"YapayZeka": { "ApiAnahtari": "..." }` alanına yazın. Anahtar girilmezse uygulama çalışır; yalnızca yapay zeka düğmeleri uyarı verir.
4. `SanatMerkezi.UI` projesini başlangıç projesi yapıp çalıştırın (F5).
   İlk açılışta veritabanı (`SanatMerkeziDb`) **otomatik olarak oluşturulur** ve örnek verilerle doldurulur.
   > İsterseniz bu adımı Paket Yöneticisi Konsolu'nda elle de yapabilirsiniz:
   > `Update-Database -Project SanatMerkezi.DataAccess -StartupProject SanatMerkezi.DataAccess`

### Örnek giriş bilgileri

| Kullanıcı adı | Şifre | Rol |
|---|---|---|
| admin | admin123 | Yönetici |
| gise1 | gise123 | Gişe Görevlisi |

## Ekran Görüntüleri

| | |
|---|---|
| **Giriş** ![Giriş](docs/gorseller/giris.png) | **Ana Panel** ![Ana Panel](docs/gorseller/ana_panel.png) |
| **Eserler (kart görünümü)** ![Eserler](docs/gorseller/eserler.png) | **Etkinlikler (doluluk)** ![Etkinlikler](docs/gorseller/etkinlikler.png) |
| **Gişe** ![Gişe](docs/gorseller/gise.png) | **Yapay zeka ile sergi metni** ![Sergi metni](docs/gorseller/sergi_metni.png) |
| **AI Asistan** ![AI Asistan](docs/gorseller/ai_asistan.png) | **Satış Raporu (PDF)** ![Satış Raporu](docs/gorseller/satis_raporu.png) |

## Proje Yapısı (Katmanlı Mimari)

```
SanatMerkezi.UI          → Arayüz (DevExpress formları)
      │  sadece Business ve Entities'i bilir
      ▼
SanatMerkezi.Business    → Servisler, iş kuralları, doğrulama, yapay zeka
      │
      ▼
SanatMerkezi.DataAccess  → EF Core DbContext, yapılandırmalar, repository, migration, örnek veriler
      │
      ▼
SanatMerkezi.Entities    → Varlık sınıfları (hiçbir katmana bağımlı değil)

SanatMerkezi.Tests       → xUnit birim testleri (Business ve Entities'i test eder)
```

| Katman | İçindekiler |
|---|---|
| `SanatMerkezi.Entities` | `BaseEntity`, `Kisi` ve `Bilet` hiyerarşileri, `Merkez`, `Eser`, `Sergi`, `Etkinlik`, enum'lar |
| `SanatMerkezi.DataAccess` | `SanatMerkeziContext`, `IEntityTypeConfiguration` sınıfları, `IRepository<T>` / `Repository<T>`, migration'lar, `OrnekVeriYukleyici` |
| `SanatMerkezi.Business` | `BaseServis<T>` ve kayıt servisleri, `BiletServisi`, `GirisServisi`, `RaporServisi`, `PanelServisi`, özel istisnalar, yapay zeka servisleri |
| `SanatMerkezi.UI` | Giriş, Ribbon ana form, Ana Panel, generic `ListeFormuBase<T>` / `DuzenlemeFormuBase<T>`, Gişe, AI Asistan, Satış Raporu |
| `SanatMerkezi.Tests` | Varlık, iş kuralı ve yapay zeka testleri |

UI katmanı DataAccess'e **doğrudan erişmez**; tüm veri işlemleri Business servisleri üzerinden yapılır.

## Veritabanı (ER Diyagramı)

![ER Diyagramı](docs/gorseller/er_diyagrami.png)

| Tablo | Açıklama | İlişki |
|---|---|---|
| Merkezler | Kurumun şubeleri (ad benzersiz) | 1 merkez → N sergi, N etkinlik |
| Sanatcilar | Koleksiyondaki eserlerin sanatçıları | 1 sanatçı → N eser |
| Eserler | Koleksiyondaki eserler (görsel, durum, sergi metni) | N eser ↔ N sergi |
| Sergiler | Merkezlerde açılan sergiler (bitiş tarihi boşsa kalıcı) | 1 sergi → N bağlı etkinlik (isteğe bağlı) |
| SergiEserleri | Eser–Sergi çoka-çok ara tablosu | |
| Etkinlikler | Rehberli tur, atölye, söyleşi vb. | 1 etkinlik → N bilet |
| Ziyaretciler | Bilet alan ziyaretçiler | 1 ziyaretçi → N bilet |
| Biletler | Satılan biletler; Tam / Öğrenci / Müzekart **tek tabloda** (`BiletTipi` ayırıcı sütunu, TPH) | |
| Personeller | Uygulamaya giriş yapan çalışanlar (kullanıcı adı benzersiz) | |

- İlişkili kayıtlar **silinemez** (`DeleteBehavior.Restrict`). Örneğin eseri olan bir sanatçı silinmek istenirse anlaşılır bir uyarı verilir.
- Diyagramın kaynağı: [docs/er_diyagrami.mmd](docs/er_diyagrami.mmd) (Mermaid).

## Nesne Tabanlı Programlama Kavramları

| Kavram | Projede nerede |
|---|---|
| **Soyut sınıf (abstract)** | `BaseEntity`, `Kisi`, `Bilet`, `BaseServis<T>` |
| **Kalıtım** | `Sanatci`, `Ziyaretci`, `Personel` : `Kisi`; `TamBilet`, `OgrenciBilet`, `MuzeKartBilet` : `Bilet`; özel istisnalar : `SanatMerkeziException` |
| **Çok biçimlilik (polymorphism)** | `Bilet.FiyatHesapla()` her bilet türünde farklı; `Kisi.BilgiOzeti()`; `BaseServis<T>.Dogrula()` her serviste farklı |
| **virtual / override** | `Bilet.BiletAciklamasi()`, Müzekart'ta "Ücretsiz" olarak ezilir |
| **Kapsülleme** | `Kisi.Ad/Soyad` (boş olamaz, kırpılır), `Etkinlik.Kontenjan/Ucret` (negatif olamaz), `GeminiServisi`'nde gizli anahtar ve adres |
| **Arayüz (interface)** | `IRepository<T>`, `IYapayZekaServisi` (Gemini ve testteki sahte yapay zeka aynı arayüzü uygular) |
| **Generic sınıflar** | `Repository<T>`, `BaseServis<T>`, `ListeFormuBase<T>`, `DuzenlemeFormuBase<T>`, `FormAc<T>()` |
| **Şablon metot (template method)** | `BaseServis<T>.Ekle/Guncelle`: ortak akış, sınıfa özel `Dogrula()` |
| **Fabrika (factory)** | `BiletFabrikasi.Olustur(tur)` |
| **Bağımlılık enjeksiyonu** | `SergiMetniServisi` ve `EtkinlikOneriServisi` yapay zekayı yapıcıdan `IYapayZekaServisi` olarak alır |
| **Özel istisnalar** | `DogrulamaException`, `KayitBulunamadiException`, `IliskiliKayitException`, `KontenjanDoluException`, `GirisBasarisizException`, `YapayZekaException` |
| **Asenkron programlama** | Yapay zeka istekleri `async/await` ile; arayüz donmaz |

## Yapay Zeka Özellikleri

### 1. Sergi metni üretici
Eser düzenleme penceresindeki *"Yapay zeka ile sergi metni üret"* düğmesi, eserin adı, sanatçısı, yılı, tekniği ve boyutundan bir istem hazırlar, Gemini'ye gönderir ve müze duvar etiketi tarzında kısa bir Türkçe tanıtım metni üretir. Metin otomatik kaydedilmez; kullanıcı okuyup düzenledikten sonra kaydeder.

### 2. AI Asistan: kişiye özel etkinlik önerisi
Bir ziyaretçi seçilir. Ziyaretçinin profili (öğrenci, müzekart), daha önce bilet aldığı etkinlikler ve önümüzdeki günlerde yeri olan etkinlikler **numaralı liste** olarak Gemini'ye gönderilir. Yapay zeka en uygun 3 etkinliği gerekçesiyle **JSON** biçiminde döndürür. Uygulama numaraları kendi listesiyle eşleştirir; listede olmayan bir numara atlanır, yani yapay zeka olmayan bir etkinlik uyduramaz. Fiyatlar ziyaretçiye göre (öğrenci/müzekart indirimi) hesaplanır. *Seçili etkinliğe bilet kes* düğmesi Gişe'yi hazır seçimlerle açar.

| Sınıf | Görevi |
|---|---|
| `IYapayZekaServisi` | "İstemi gönder, metni al" sözleşmesi |
| `GeminiServisi` | `HttpClient` ile REST çağrısı, JSON çözümleme, sunucu meşgulse (503) otomatik yeniden deneme, hata kodlarını Türkçe mesaja çevirme |
| `SergiMetniServisi` | Eser bilgisinden istem hazırlama |
| `EtkinlikOneriServisi` | Ziyaretçi ve etkinliklerden istem hazırlama, JSON yanıtı çözümleme, fiyat hesaplama |

**Gizlilik:** Yapay zekaya ziyaretçinin adı, telefonu ve e-postası **gönderilmez** (birim testiyle de doğrulanmıştır).

## Raporlar ve Dışa Aktarma

- **Satış Raporu:** Seçilen tarih aralığında satılan biletler merkeze göre gruplanır. Her etkinlik için tam/öğrenci/müzekart adedi, doluluk oranı ve ciro; her merkez ve tüm rapor için toplamlar gösterilir.
- **Excel ve PDF:** Tüm liste ekranlarında ve Satış Raporu'nda *Excel'e Aktar* ve *PDF'e Aktar* düğmeleri vardır. PDF yatay sayfada, başlık, tarih ve sayfa numarasıyla oluşturulur. Filtre, sıralama, gruplar ve toplamlar dosyaya da geçer.

## Testler

- **Otomatik birim testleri** (`SanatMerkezi.Tests`, xUnit, **41 test**): bilet fiyatlarının çok biçimli hesaplanması, kapsülleme kuralları, e-posta/telefon doğrulama, şifre özeti, rapor tarih kontrolü ve yapay zeka yanıtının çözümlenmesi. Yapay zeka testleri `IYapayZekaServisi`'ni uygulayan **sahte** bir sınıfla çalışır; gerçek API çağrılmaz.
  Çalıştırmak için: Visual Studio → **Test → Test Gezgini → Tümünü Çalıştır**.
- **Elle test senaryoları:** [docs/TEST_SENARYOLARI.md](docs/TEST_SENARYOLARI.md)

## Güvenlik

- Bağlantı cümlesi ve API anahtarı **yalnızca** yerel `appsettings.json` dosyasındadır; bu dosya `.gitignore` ile depodan hariç tutulur. Depoda boş şablon (`appsettings.example.json`) bulunur.
- Şifreler veritabanında düz metin olarak değil, **SHA-256 özeti** olarak saklanır.
- Bilet satışı `Serializable` veritabanı işlemi (transaction) içinde yapılır; aynı anda iki satışta kontenjan aşılamaz.

## Proje Gereksinimlerinin Karşılanması

| Gereksinim | Karşılanma |
|---|---|
| C#, Visual Studio, Windows Forms | ✅ .NET 10, Visual Studio 2026 |
| DevExpress kullanımı | ✅ Ribbon, Grid/TileView, LayoutControl, ChartControl, XtraPrinting, SearchLookUpEdit... |
| Veritabanı (Access hariç), EF Core önerilir | ✅ SQL Server LocalDB + EF Core 10 Code First |
| Birden fazla ilişkili tablo | ✅ 9 tablo; bire-çok ve çoka-çok ilişkiler |
| CRUD işlemleri | ✅ 6 kayıt türünde ekleme, listeleme, güncelleme, silme |
| Girdi doğrulama ve anlamlı hata mesajları | ✅ Servis doğrulamaları + özel istisna sınıfları |
| OOP kavramları | ✅ Bkz. [Nesne Tabanlı Programlama Kavramları](#nesne-tabanlı-programlama-kavramları) |
| Katmanlı mimari | ✅ Entities / DataAccess / Business / UI |
| **Yapay zeka özelliği (zorunlu)** | ✅ Sergi metni üretici + AI Asistan (Gemini API) |
| Rapor / dışa aktarma (isteğe bağlı) | ✅ Satış Raporu, Excel ve PDF |
| GitHub, düzenli commit, README | ✅ Gün gün anlamlı commit'ler, bu dosya |
| Gizli bilgilerin depoya konmaması | ✅ `appsettings.json` `.gitignore`'da |

## Veri Kaynağı ve Yapay Zeka Kullanımı

**Örnek veriler:** Uygulamadaki örnek veriler, İzmir'deki Arkas Sanat merkezlerinin internet sitesindeki ([arkassanat.com](https://arkassanat.com)) bilgilerden uyarlanmıştır. Fiyat ve kontenjan bilgileri örnek amaçlıdır. Proje eğitim amaçlı olup kurumla bir bağlantısı yoktur.

**Geliştirme sürecinde yapay zeka desteği:** Projenin planlanması, kodun yazılması ve açıklanmasında yapay zeka asistanından (Claude) yardım alınmıştır. Yapılan her adım derlenip denenmiş, sunum ve rapor için ayrıntılı notlar ([docs/SUNUM_NOTLARI.md](docs/SUNUM_NOTLARI.md)) tutulmuştur. Ayrıntılar proje raporunda belirtilmiştir.
