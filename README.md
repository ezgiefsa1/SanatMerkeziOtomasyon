# Sanat Merkezi Otomasyon Sistemi

Birden fazla şubesi olan bir sanat kurumunun sergilerini, eser koleksiyonunu, etkinliklerini, ziyaretçilerini ve bilet satışlarını yöneten, yapay zeka destekli bir Windows masaüstü uygulamasıdır.

> 🚧 Proje geliştirme aşamasındadır. Bu dosya her aşamada güncellenecektir.

## Kullanılan Teknolojiler

- C# / .NET 10
- Windows Forms + DevExpress 26.1 (30 günlük deneme sürümü)
- Entity Framework Core 10 (Code First, Migrations)
- Microsoft SQL Server (LocalDB)
- Yapay zeka: Google Gemini API (REST, `HttpClient`)
- Grafikler: DevExpress ChartControl
- Birim testleri: xUnit
- Sürüm kontrolü: Git & GitHub

## Proje Yapısı (Katmanlı Mimari)

| Katman | Görevi | Durum |
|---|---|---|
| `SanatMerkezi.Entities` | Veritabanı tablolarına karşılık gelen sınıflar | ✅ Tamamlandı |
| `SanatMerkezi.DataAccess` | EF Core, DbContext, migration, generic repository, örnek veriler | ✅ Tamamlandı |
| `SanatMerkezi.Business` | Servisler, doğrulama kuralları, özel istisna sınıfları, bilet satışı, giriş | ✅ Tamamlandı |
| `SanatMerkezi.UI` | DevExpress arayüzü (giriş, Ribbon ana form, grafikli Ana Panel, generic liste/düzenleme formları; Merkez, Sanatçı, Eser (kart görünümü), Sergi, Etkinlik, Ziyaretçi, Gişe/bilet satış, AI Asistan ve Satış Raporu ekranları) | ✅ Tamamlandı |
| `SanatMerkezi.Tests` | xUnit birim testleri (veritabanı gerektirmeyen iş kuralları, sahte yapay zeka ile) | ✅ Tamamlandı |

## Sınıf Hiyerarşisi

```
BaseEntity (abstract)
├── Merkez
├── Eser
├── Sergi
├── Etkinlik
├── Kisi (abstract)
│   ├── Sanatci
│   ├── Ziyaretci
│   └── Personel
└── Bilet (abstract)
    ├── TamBilet
    ├── OgrenciBilet
    └── MuzeKartBilet
```

## Veritabanı Tabloları

| Tablo | Açıklama | İlişki |
|---|---|---|
| Merkezler | Kurumun şubeleri | 1 merkez → N sergi, N etkinlik |
| Sanatcilar | Koleksiyondaki eserlerin sanatçıları | 1 sanatçı → N eser |
| Eserler | Koleksiyondaki sanat eserleri | N eser ↔ N sergi |
| Sergiler | Merkezlerde açılan sergiler (bitiş tarihi boşsa kalıcı) | |
| SergiEserleri | Eser-Sergi çoka-çok ara tablosu | |
| Etkinlikler | Rehberli tur, atölye, söyleşi vb. | 1 etkinlik → N bilet |
| Ziyaretciler | Bilet alan ziyaretçiler | 1 ziyaretçi → N bilet |
| Biletler | Satılan biletler (Tam / Öğrenci / Müzekart tek tabloda) | |
| Personeller | Uygulamaya giriş yapan çalışanlar | |

## Kurulum

1. Depoyu klonlayın ve `SanatMerkeziOtomasyon.slnx` dosyasını Visual Studio 2026 ile açın.
2. Çözüm klasöründeki `appsettings.example.json` dosyasını **`appsettings.json`** adıyla kopyalayın ve bağlantı cümlesini yazın. Yerel LocalDB için:
   ```
   Server=(localdb)\\MSSQLLocalDB;Database=SanatMerkeziDb;Trusted_Connection=True;TrustServerCertificate=True
   ```
   > `appsettings.json` gizli bilgiler içerdiği için `.gitignore` ile depodan hariç tutulmuştur.
3. Araçlar → NuGet Paket Yöneticisi → Paket Yöneticisi Konsolu'nu açın, **Varsayılan proje** olarak `SanatMerkezi.DataAccess` seçin ve çalıştırın:
   ```
   Update-Database -Project SanatMerkezi.DataAccess -StartupProject SanatMerkezi.DataAccess
   ```
   Veritabanı (`SanatMerkeziDb`) SQL Server LocalDB üzerinde oluşturulur ve örnek verilerle doldurulur.
   > Bu adım isteğe bağlıdır: uygulama ilk açılışta veritabanını kendisi de oluşturur.
4. **(Yapay zeka özelliği için)** [Google AI Studio](https://aistudio.google.com/apikey)'dan ücretsiz bir Gemini API anahtarı alın ve `appsettings.json` içindeki `"YapayZeka": { "ApiAnahtari": "..." }` alanına yazın. Anahtar girilmezse uygulama çalışır, yalnızca yapay zeka düğmesi uyarı verir.
5. DevExpress 26.1 bileşenlerinin kurulu olduğundan emin olun ([30 günlük deneme](https://www.devexpress.com/products/try/)).
6. `SanatMerkezi.UI` projesini başlangıç projesi yapıp çalıştırın (F5).

### Örnek giriş bilgileri

| Kullanıcı adı | Şifre | Rol |
|---|---|---|
| admin | admin123 | Yönetici |
| gise1 | gise123 | Gişe Görevlisi |

## Yapay Zeka Özelliği

**Sergi metni üretici:** Eser düzenleme penceresindeki *"Yapay zeka ile sergi metni üret"* düğmesi, eserin adı, sanatçısı, yılı, tekniği ve boyutundan bir istem (prompt) hazırlar, Google Gemini API'ye gönderir ve müze duvar etiketi tarzında kısa bir Türkçe tanıtım metni üretir. Metin "Açıklama" alanına yazılır; kullanıcı düzenleyip kaydedebilir.

| Sınıf | Katman | Görevi |
|---|---|---|
| `IYapayZekaServisi` | Business | "İstemi gönder, metni al" sözleşmesi (arayüz) |
| `GeminiServisi` | Business | Arayüzün Gemini uygulaması: `HttpClient` ile REST çağrısı, JSON çözümleme, hata kodlarını Türkçeye çevirme |
| `SergiMetniServisi` | Business | Eser bilgilerinden istemi hazırlar; yapay zeka servisini yapıcıdan alır (bağımlılık enjeksiyonu) |
| `YapayZekaException` | Business | Anahtar yok/geçersiz, kota doldu, bağlantı yok gibi durumlar için özel istisna |

**AI Asistan (kişiye özel etkinlik önerisi):** Şeritteki *AI Asistan* ekranında bir ziyaretçi seçilir. Ziyaretçinin profili (öğrenci, müzekart) ve daha önce bilet aldığı etkinlikler ile önümüzdeki günlerde yeri olan etkinlikler Gemini'ye gönderilir. Yapay zeka en uygun 3 etkinliği gerekçesiyle JSON biçiminde döndürür; uygulama bunları ziyaretçinin ödeyeceği fiyatla (öğrenci/müzekart indirimi uygulanmış) tabloda gösterir. *Seçili etkinliğe bilet kes* düğmesi Gişe ekranını etkinlik ve ziyaretçi seçili halde açar.

| Sınıf | Görevi |
|---|---|
| `EtkinlikOneriServisi` | İstemi hazırlar, JSON yanıtı çözümler, numaraları gerçek etkinliklerle eşleştirir (listede olmayan numara atlanır) |
| `AiAsistanForm` | Ziyaretçi seçimi, geçmiş biletler, öneriler tablosu |

Gizlilik: yapay zekaya ziyaretçinin adı, telefonu ve e-postası gönderilmez.

API anahtarı ve model adı `appsettings.json` dosyasından okunur; kodda veya depoda yer almaz.

## Ana Panel

Uygulama açıldığında gelen gösterge paneli: 6 özet kutusu (merkez, eser, açık sergi, yaklaşan etkinlik, son 30 günde satılan bilet ve ciro), son 14 günün günlük satış grafiği, bilet türlerine göre dağılım (halka grafik), merkezlere göre ciro (yatay çubuk) ve yaklaşan etkinliklerin doluluk çubukları. Verinin tamamı `PanelServisi` tarafından tek seferde hazırlanır.

## Raporlar ve Dışa Aktarma

- **Satış Raporu:** Seçilen tarih aralığında satılan biletler merkeze göre gruplanır. Her etkinlik için tam/öğrenci/müzekart adedi, doluluk oranı ve ciro; her merkez ve tüm rapor için toplamlar gösterilir.
- **Excel ve PDF:** Tüm liste ekranlarında ve Satış Raporu'nda *Excel'e Aktar* ve *PDF'e Aktar* düğmeleri vardır. PDF yatay sayfada, başlık, tarih ve sayfa numarasıyla oluşturulur.

## Testler

- **Otomatik birim testleri** (`SanatMerkezi.Tests`, xUnit, 41 test): bilet fiyatlarının çok biçimli hesaplanması, kapsülleme kuralları, e-posta/telefon doğrulama, şifre özeti, rapor tarih kontrolü ve yapay zeka yanıtının çözümlenmesi. Yapay zeka testleri `IYapayZekaServisi`'ni uygulayan **sahte** bir sınıfla çalışır; gerçek API çağrılmaz.
  Çalıştırmak için: Visual Studio → **Test → Test Gezgini → Tümünü Çalıştır**.
- **Elle test senaryoları:** [docs/TEST_SENARYOLARI.md](docs/TEST_SENARYOLARI.md)

## Veri Kaynağı

Uygulamadaki örnek veriler, İzmir'deki Arkas Sanat merkezlerinin internet sitesindeki ([arkassanat.com](https://arkassanat.com)) bilgilerden uyarlanmıştır. Fiyat ve kontenjan bilgileri örnek amaçlıdır. Proje eğitim amaçlı olup kurumla bir bağlantısı yoktur.
