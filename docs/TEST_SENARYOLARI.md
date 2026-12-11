# Test Senaryoları

Uygulama iki şekilde test edildi:

1. **Otomatik birim testleri** (`SanatMerkezi.Tests`, xUnit): veritabanı gerektirmeyen iş kuralları. Visual Studio → Test → Test Gezgini → Tümünü Çalıştır. Sonuç: **41 / 41 başarılı**.
2. **Elle (manuel) testler**: aşağıdaki tablolar. Ekran akışları, veritabanı işlemleri ve yapay zeka bağlantısı uygulama çalıştırılarak denenir. Her senaryo denendikçe "Sonuç" sütunu ☐ → ✅ (ya da sorun varsa ❌ ve not) olarak işaretlenir.

Başlangıç durumu: örnek verilerle dolu veritabanı, `admin / admin123` ile giriş.

---

## 1. Otomatik birim testleri

| Dosya | Test sayısı | Kapsam |
|---|---|---|
| `VarlikTestleri.cs` | 17 | Bilet fabrikası ve her türün fiyatı (çok biçimlilik), Müzekart açıklaması (virtual/override), negatif kontenjan/ücret ve boş ad engeli (kapsülleme), doluluk hesabı, `BilgiOzeti` (soyut metot), sergi açık/kalıcı |
| `IsKuraliTestleri.cs` | 13 | E-posta ve telefon doğrulama, SHA-256 şifre özeti, rapor tarih aralığı kontrolü |
| `YapayZekaTestleri.cs` | 11 | Sergi metni (sahte yapay zeka ile), öneri JSON'unun çözümlenmesi, geçersiz/tekrar eden numaraların atlanması, en fazla 3 öneri, bozuk yanıtta hata, istemde kişisel bilgi bulunmaması |

> `[Theory]` testleri her `[InlineData]` satırı için ayrı sayılır.

---

## 2. Giriş

| # | Adım | Beklenen sonuç | Sonuç |
|---|---|---|---|
| G1 | `admin` / `admin123` ile giriş | Ana form açılır, durum çubuğunda "Sistem Yöneticisi (Yönetici)" | ☐ |
| G2 | `admin` / yanlış şifre | "Kullanıcı adı veya şifre hatalı." uyarısı, giriş penceresi açık kalır | ☐ |
| G3 | Kullanıcı adı boş, Giriş | "Kullanıcı adı ve şifre boş bırakılamaz." | ☐ |
| G4 | Oturumu Kapat → Evet | Uygulama yeniden başlar, giriş ekranı gelir | ☐ |

## 3. Kayıt ekranları (CRUD ve doğrulama)

| # | Adım | Beklenen sonuç | Sonuç |
|---|---|---|---|
| K1 | Merkezler → Yeni → ad boş → Kaydet | "... boş bırakılamaz." uyarısı, pencere açık kalır | ☐ |
| K2 | Merkezler → mevcut bir adla yeni merkez | "\"...\" adında bir merkez zaten var." | ☐ |
| K3 | Sanatçılar → Gustave Courbet → Sil | "Bu sanatçının koleksiyonda kayıtlı eserleri var..." (`IliskiliKayitException`), silinmez | ☐ |
| K4 | Ziyaretçiler → Yeni → e-posta `elif.ornek.com` | E-posta geçersiz uyarısı | ☐ |
| K5 | Ziyaretçiler → telefon `12345` | "Telefon numarası 10 veya 11 haneli olmalıdır" | ☐ |
| K6 | Etkinlikler → Yeni → geçmiş tarih | "Yeni etkinliğin tarihi geçmişte olamaz." | ☐ |
| K7 | Etkinlikler → satılan biletten küçük kontenjan | Kontenjan uyarısı | ☐ |
| K8 | Sergiler → bitiş tarihi başlangıçtan önce | "Bitiş tarihi başlangıç tarihinden önce olamaz." | ☐ |
| K9 | Sergiler → eser seç / kaldır → Kaydet → tekrar aç | Seçimler korunur (çoka-çok ilişki) | ☐ |
| K10 | Eserler → görsel seç (5 MB üstü) | "Eser görseli en fazla 5 MB olabilir..." | ☐ |
| K11 | Eserler → Kart / Liste görünümü | Görünüm değişir, kartlarda görsel ve durum | ☐ |
| K12 | Herhangi bir liste → Excel'e Aktar | .xlsx oluşur, filtrelenmiş liste görünür | ☐ |
| K13 | Herhangi bir liste → PDF'e Aktar | Yatay PDF, başlık, tarih, sayfa numarası | ☐ |
| K14 | Düzenleme penceresi küçük ekranda | Kaydet/Vazgeç her zaman görünür, alanlar kaydırılabilir | ☐ |

## 4. Gişe (bilet satışı)

| # | Adım | Beklenen sonuç | Sonuç |
|---|---|---|---|
| B1 | Etkinlik seç, öğrenci ziyaretçi seç | Bilet türü kendiliğinden "Öğrenci" olur | ☐ |
| B2 | Adet 2, tür Öğrenci (taban 400 ₺) | Toplam 400,00 ₺, "OgrenciBilet.FiyatHesapla() ile hesaplandı" | ☐ |
| B3 | Tür Müzekart | Toplam 0,00 ₺, açıklamada "Ücretsiz" | ☐ |
| B4 | Bileti Kes | Satılan sayısı artar, son satışlarda yeni satırlar | ☐ |
| B5 | Öğrenci olmayan ziyaretçiye öğrenci bileti | "... öğrenci olarak kayıtlı değil; öğrenci bileti satılamaz." (`DogrulamaException`) | ☐ |
| B6 | Dolu etkinlik (Aileyle Keşif 8/8) → Bileti Kes | "Kontenjan Dolu" uyarısı (`KontenjanDoluException`) | ☐ |
| B7 | Son satışlardan bilet seç → İptal | Doluluk bir azalır | ☐ |

## 5. Yapay zeka

| # | Adım | Beklenen sonuç | Sonuç |
|---|---|---|---|
| Y1 | Eser → "Yapay zeka ile sergi metni üret" | Birkaç saniye "Üretiliyor...", sonra Türkçe tanıtım metni | ☐ |
| Y2 | Açıklama doluyken Y1 | "Mevcut metin değiştirilecek" onayı | ☐ |
| Y3 | Sunucu meşgul (HTTP 503) | Otomatik 3 deneme; olmazsa "sunucu çok yoğun" uyarısı, uygulama çökmez | ☐ |
| Y4 | `appsettings.json`'da anahtar boş | "API anahtarı bulunamadı" uyarısı | ☐ |
| Y5 | AI Asistan → Elif Kaya → Yapay zekaya sor | 3 öneri, öğrenci fiyatıyla, gerekçeler ve genel not | ☐ |
| Y6 | Öneri seç → Seçili etkinliğe bilet kes | Gişe açılır, etkinlik ve ziyaretçi seçili, tür Öğrenci | ☐ |
| Y7 | İnternet kapalıyken öneri iste | "Yapay zeka servisine bağlanılamadı" uyarısı | ☐ |

## 6. Ana Panel ve raporlar

| # | Adım | Beklenen sonuç | Sonuç |
|---|---|---|---|
| P1 | Uygulama açılışı | Ana Panel: 6 özet kutusu, 3 grafik, doluluk listesi | ☐ |
| P2 | Gişe'de bilet sat → Ana Panel → Yenile | Bugünün çubuğu ve bilet/ciro kutuları artar | ☐ |
| R1 | Raporlar → Satış Raporu | Son 30 gün, merkeze göre gruplu, grup ve genel toplamlar | ☐ |
| R2 | Bitiş < başlangıç → Raporu getir | "Bitiş tarihi başlangıç tarihinden önce olamaz." | ☐ |
| R3 | Satış Raporu → PDF / Excel | Gruplar ve toplamlar dosyada da var | ☐ |
| R4 | Aynı adla Excel kaydet, dosya Excel'de açıkken | "Dosya başka bir programda açık olabilir" uyarısı | ☐ |

## 7. Güvenlik ve yapılandırma

| # | Kontrol | Sonuç |
|---|---|---|
| S1 | `appsettings.json` (bağlantı cümlesi, API anahtarı) `.gitignore`'da, GitHub'da yok | ☐ |
| S2 | Şifreler veritabanında SHA-256 özeti olarak saklanıyor | ☐ |
| S3 | Yapay zekaya ziyaretçinin adı, telefonu, e-postası gönderilmiyor (birim testiyle de doğrulandı) | ☐ |
| S4 | `appsettings.json` yoksa uygulama açılışta "appsettings.json dosyası bulunamadı" uyarısı veriyor | ☐ |
