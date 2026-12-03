# Sanat Merkezi Otomasyon Sistemi

Birden fazla şubesi olan bir sanat kurumunun sergilerini, eser koleksiyonunu, etkinliklerini, ziyaretçilerini ve bilet satışlarını yöneten, yapay zeka destekli bir Windows masaüstü uygulamasıdır.

> 🚧 Proje geliştirme aşamasındadır. Bu dosya her aşamada güncellenecektir.

## Kullanılan Teknolojiler

- C# / .NET 10
- Windows Forms + DevExpress
- Entity Framework Core
- Microsoft SQL Server (LocalDB)
- Yapay zeka: Gemini API (planlanan)
- Sürüm kontrolü: Git & GitHub

## Proje Yapısı (Katmanlı Mimari)

| Katman | Görevi | Durum |
|---|---|---|
| `SanatMerkezi.Entities` | Veritabanı tablolarına karşılık gelen sınıflar | ✅ Tamamlandı |
| `SanatMerkezi.DataAccess` | EF Core, DbContext, Repository | ⏳ |
| `SanatMerkezi.Business` | İş kuralları, doğrulama, yapay zeka servisi | ⏳ |
| `SanatMerkezi.UI` | DevExpress arayüzü | ⏳ |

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

## Kurulum

*(Veri erişim katmanı tamamlandığında eklenecek.)*
