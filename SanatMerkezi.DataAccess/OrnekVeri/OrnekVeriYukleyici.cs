using SanatMerkezi.DataAccess.Context;
using SanatMerkezi.Entities;
using SanatMerkezi.Entities.Biletler;
using SanatMerkezi.Entities.Enumlar;
using SanatMerkezi.Entities.Kisiler;

namespace SanatMerkezi.DataAccess.OrnekVeri
{
    /// <summary>
    /// ÖRNEK VERİ YÜKLEYİCİ (SEED)
    ///
    /// Veritabanı boşsa uygulamanın gösterilebilir olması için başlangıç verilerini ekler.
    ///
    /// VERİ KAYNAĞI: Merkezler, adresler, ziyaret saatleri, sergiler, etkinlikler, sanatçılar
    /// ve eserler İzmir'deki Arkas Sanat merkezlerinin internet sitesinden (arkassanat.com,
    /// Aralık 2026) UYARLANMIŞTIR:
    ///  - Merkez adlarından kurum adı çıkarılmıştır.
    ///  - Ziyaretçiler ve personel hayalidir.
    ///  - Bilet fiyatları sitedeki genel giriş ücretinden (tam 400 ₺, indirimli 200 ₺) uyarlanmıştır;
    ///    atölye/söyleşi ücretleri ve kontenjanlar örnektir.
    ///  - Tekrarlanan etkinliklerin bazı tarihleri, sunum dönemine denk gelecek şekilde çoğaltılmıştır.
    ///
    /// NE ZAMAN ÇALIŞIR?
    /// SanatMerkeziContext.OnConfiguring içindeki UseSeeding sayesinde
    /// "Update-Database" komutunda ve uygulama veritabanını hazırlarken otomatik çalışır.
    /// Merkezler tablosu doluysa hiçbir şey yapmaz; yani veriler iki kez eklenmez.
    /// </summary>
    public static class OrnekVeriYukleyici
    {
        // Şifreler veritabanına açık metin olarak yazılmaz; SHA-256 özetleri yazılır.
        //   admin   / admin123
        //   gise1   / gise123
        private const string Admin123Hash = "240be518fabd2724ddb6f04eeb1da5967448d7e831c08c8fa822809f74c720a9";
        private const string Gise123Hash = "4145f65728b65ba318c1f90a61cbd821626713d80dbb3c82109c59c46c23c64a";

        public static void Yukle(SanatMerkeziContext context)
        {
            if (context.Merkezler.Any())
                return;     // Veri zaten var, tekrar ekleme.

            // ===================== MERKEZLER =====================
            const string standartSaat = "Pazartesi hariç her gün 10:00-18:00";

            var alsancak = new Merkez { Ad = "Sanat Merkezi Alsancak", Adres = "Fransa Sokak (1380 Sk.) No:1 Alsancak, Konak/İzmir", CalismaSaatleri = standartSaat + ", Perşembe 10:00-20:00" };
            var denizTarihi = new Merkez { Ad = "Deniz Tarihi Merkezi", Adres = "80. Sk. No:28, 35040 Bornova/İzmir", CalismaSaatleri = standartSaat };
            var bornova = new Merkez { Ad = "Sanat Merkezi Bornova", Adres = "Erzene Mah., Gençlik Cad. No:15, 35040 Bornova/İzmir", CalismaSaatleri = standartSaat };
            var urla = new Merkez { Ad = "Sanat Merkezi Urla", Adres = "Yenice Mah., Sefaköy Cad. No:23, Urla/İzmir", CalismaSaatleri = "Pazartesi ve Salı hariç her gün 10:00-18:00" };
            var alacati = new Merkez { Ad = "Sanat Merkezi Alaçatı", Adres = "Alaçatı Mah. 12500 Sk. No:2, Çeşme/İzmir", CalismaSaatleri = standartSaat };
            var goztepe = new Merkez { Ad = "Sanat Merkezi Göztepe", Adres = "Çankaya Mah., Ayşe Mayda Sk. No:10, 35280 Konak/İzmir", CalismaSaatleri = standartSaat };
            var mistral = new Merkez { Ad = "Mistral Sanat Merkezi", Adres = "Mistral Binası, Ankara Asfaltı Cd. No:15, 35170 Konak/İzmir", CalismaSaatleri = standartSaat + ", Cuma 10:00-20:00" };

            context.Merkezler.AddRange(alsancak, denizTarihi, bornova, urla, alacati, goztepe, mistral);

            // ===================== SANATÇILAR VE ESERLER =====================
            // Yardımcı (yerel fonksiyon): kısa yoldan sanatçı oluşturur.
            Sanatci S(string ad, string soyad, int dogum, int olum, string uyruk) =>
                new Sanatci { Ad = ad, Soyad = soyad, DogumYili = dogum, OlumYili = olum, Uyruk = uyruk };

            var courbet = S("Gustave", "Courbet", 1819, 1877, "Fransız");
            var sisley = S("Alfred", "Sisley", 1839, 1899, "İngiliz");
            var bouguereau = S("William-Adolphe", "Bouguereau", 1825, 1905, "Fransız");
            var gerome = S("Jean-Léon", "Gérôme", 1824, 1904, "Fransız");
            var godward = S("John William", "Godward", 1861, 1922, "İngiliz");
            var lauge = S("Achille", "Laugé", 1861, 1943, "Fransız");
            var rodin = S("Auguste", "Rodin", 1840, 1917, "Fransız");
            var claudel = S("Camille", "Claudel", 1864, 1943, "Fransız");
            var dali = S("Salvador", "Dalí", 1904, 1989, "İspanyol");
            var braque = S("Georges", "Braque", 1882, 1963, "Fransız");
            var vlaminck = S("Maurice", "de Vlaminck", 1876, 1958, "Fransız");
            var vasarely = S("Victor", "Vasarely", 1906, 1997, "Macar-Fransız");
            var berk = S("Nurullah", "Berk", 1906, 1982, "Türk");
            var iyem = S("Nuri", "İyem", 1915, 2005, "Türk");
            var sekerAhmet = S("Şeker Ahmet", "Paşa", 1841, 1907, "Türk");

            context.Sanatcilar.AddRange(courbet, sisley, bouguereau, gerome, godward, lauge, rodin,
                                        claudel, dali, braque, vlaminck, vasarely, berk, iyem, sekerAhmet);

            const string yagliboya = "Tuval üzerine yağlıboya";
            int envanter = 1;
            Eser E(Sanatci sanatci, string ad, int? yil, string teknik, string? boyut = null) =>
                new Eser { Sanatci = sanatci, Ad = ad, Yil = yil, Teknik = teknik, Boyut = boyut, EnvanterNo = $"KOL-{envanter++:000}" };

            var karadaGeyikler = E(courbet, "Karda Geyikler", 1865, yagliboya);
            var saintMammes = E(sisley, "İlkbaharda Saint-Mammès Tepeleri", 1880, yagliboya);
            var balikciKadin = E(bouguereau, "Balıkçı Kadın", 1890, yagliboya);
            var sokrates = E(gerome, "Sokrates'in Aspasia'nın Evinde Alkibiades'i Arayışı", 1861, yagliboya);
            var kalpGencken = E(godward, "Kalp Gençken", 1902, yagliboya);
            var naturmort = E(lauge, "Elmalı ve Portakallı Natürmort", 1892, yagliboya);
            var opucuk = E(rodin, "Öpücük", 1914, "Kahverengi patinalı bronz");
            var vals = E(claudel, "Vals", null, "Patinalı bronz");
            var venus = E(dali, "Venus Spaciale", 1984, "Bronz, altın yaldız patina");
            var romSisesi = E(braque, "Rom Şişesi", 1920, "Panel üzerine yağlıboya ve kum");
            var cezannePeyzaj = E(vlaminck, "Cézanne Tarzı Peyzaj", 1912, yagliboya);
            var odalik = E(berk, "Odalık", null, yagliboya, "53,5 x 72,5 cm");
            var pembeliPortre = E(iyem, "Pembeli Portre", null, yagliboya, "27,5 x 29,5 cm");
            var ormanKirikDal = E(sekerAhmet, "Orman ve Kırık Dal", 1895, yagliboya, "75,5 x 102,5 cm");

            context.Eserler.AddRange(karadaGeyikler, saintMammes, balikciKadin, sokrates, kalpGencken, naturmort,
                                     opucuk, vals, venus, romSisesi, cezannePeyzaj, odalik, pembeliPortre, ormanKirikDal);

            // ===================== SERGİLER =====================
            // BitisTarihi = null -> kalıcı sergi
            var lumina = new Sergi
            {
                Ad = "Lumina: Renk ve Işık Sanatı",
                Merkez = mistral,
                BaslangicTarihi = new DateTime(2026, 9, 26),
                BitisTarihi = new DateTime(2027, 2, 14),
                Aciklama = "20. yüzyılın başından 1970'lere uzanan dönemde renk ve ışığın sanattaki dönüşümünü yedi tematik bölümde ele alan uluslararası sergi.",
                Eserler = { romSisesi, cezannePeyzaj }
            };
            var gozSozden = new Sergi
            {
                Ad = "Göz Sözden Önce Gelir",
                Merkez = alacati,
                BaslangicTarihi = new DateTime(2026, 5, 15),
                BitisTarihi = new DateTime(2027, 1, 3),
                Aciklama = "Görmenin ve bakmanın dil öncesi deneyimine odaklanan çağdaş sanat sergisi."
            };
            var vasarelySergisi = new Sergi
            {
                Ad = "Koleksiyonda Victor Vasarely (1906-1997)",
                Merkez = alacati,
                BaslangicTarihi = new DateTime(2026, 6, 1),
                BitisTarihi = null,
                Aciklama = "Op-art akımının öncüsü Vasarely'nin koleksiyondaki eserlerinden bir seçki."
            };
            var turkResmi = new Sergi
            {
                Ad = "Koleksiyonda Türk Resmi",
                Merkez = goztepe,
                BaslangicTarihi = new DateTime(2025, 12, 1),
                BitisTarihi = null,
                Aciklama = "Osmanlı dönemi saray ve asker ressamlarından 1914 ve 1968 kuşaklarına uzanan Türk resminin dönüşümü.",
                Eserler = { odalik, pembeliPortre, ormanKirikDal }
            };
            var halilar = new Sergi
            {
                Ad = "Koleksiyonda 15. ve 19. Yüzyıl Anadolu Halıları",
                Merkez = bornova,
                BaslangicTarihi = new DateTime(2026, 6, 15),
                BitisTarihi = null,
                Aciklama = "Koleksiyondaki tarihi Anadolu halılarından oluşan kalıcı sergi."
            };
            var koleksiyon = new Sergi
            {
                Ad = "Koleksiyon",
                Merkez = urla,
                BaslangicTarihi = new DateTime(2026, 3, 1),
                BitisTarihi = null,
                Aciklama = "16. yüzyıldan 20. yüzyıla Avrupa resim ve heykelinden seçkin örnekler.",
                Eserler = { karadaGeyikler, saintMammes, balikciKadin, sokrates, kalpGencken, naturmort, opucuk, venus }
            };

            context.Sergiler.AddRange(lumina, gozSozden, vasarelySergisi, turkResmi, halilar, koleksiyon);

            // Bir sergiye eklenmiş eserlerin durumu "Sergide" olur; diğerleri varsayılan olarak "Depoda".
            foreach (Sergi sergi in new[] { lumina, turkResmi, koleksiyon })
                foreach (Eser eser in sergi.Eserler)
                    eser.Durum = EserDurumu.Sergide;

            // Örnek: bakım için sergiden alınmış, şu an hiçbir sergide olmayan bir eser.
            vals.Durum = EserDurumu.Restorasyonda;
            // Görseller boş bırakıldı; uygulamadaki eser ekranından eklenebilir.

            // ===================== ETKİNLİKLER =====================
            var etkinlikler = new List<Etkinlik>();

            Etkinlik Etk(string ad, EtkinlikTuru tur, Merkez merkez, Sergi? sergi,
                         int yil, int ay, int gun, int saat, int dakika, int sure, int kontenjan, decimal ucret)
            {
                var e = new Etkinlik
                {
                    Ad = ad, Tur = tur, Merkez = merkez, Sergi = sergi,
                    Tarih = new DateTime(yil, ay, gun, saat, dakika, 0),
                    SureDakika = sure, Kontenjan = kontenjan, Ucret = ucret
                };
                etkinlikler.Add(e);
                return e;
            }

            // 5 Aralık (Cumartesi) atölyeleri
            var kisinRenkleri = Etk("Müzede Öğreniyorum: Kışın Renkleri", EtkinlikTuru.Atolye, goztepe, turkResmi, 2026, 12, 5, 11, 0, 60, 15, 300);
            var mimarlik1 = Etk("Çocuk ve Mimarlık Atölyesi", EtkinlikTuru.Atolye, mistral, null, 2026, 12, 5, 12, 0, 90, 12, 300);
            var kasifler = Etk("Sergi Turu: Kâşifler ve Maceracılar", EtkinlikTuru.RehberliTur, denizTarihi, null, 2026, 12, 5, 14, 0, 60, 20, 400);
            Etk("Bir Manzaranın İçinde", EtkinlikTuru.Atolye, goztepe, turkResmi, 2026, 12, 5, 14, 30, 120, 15, 300);
            var mimarlik2 = Etk("Çocuk ve Mimarlık Atölyesi", EtkinlikTuru.Atolye, mistral, null, 2026, 12, 5, 15, 0, 90, 12, 300);

            // Göztepe pazar turları
            var goztepeTur1 = Etk("Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, goztepe, turkResmi, 2026, 12, 6, 15, 0, 60, 20, 400);
            var goztepeTur2 = Etk("Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, goztepe, turkResmi, 2026, 12, 20, 15, 0, 60, 20, 400);
            Etk("Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, goztepe, turkResmi, 2026, 12, 27, 15, 0, 60, 20, 400);
            Etk("Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, goztepe, turkResmi, 2027, 1, 3, 15, 0, 60, 20, 400);
            Etk("Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, goztepe, turkResmi, 2027, 1, 10, 15, 0, 60, 20, 400);

            // Aile ve çocuk etkinlikleri
            var oryantiring = Etk("Aileyle Oryantiring", EtkinlikTuru.Atolye, urla, koleksiyon, 2026, 12, 12, 11, 0, 90, 20, 250);
            Etk("Çocuklar İçin Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, denizTarihi, null, 2026, 12, 12, 11, 0, 60, 20, 400);
            Etk("Müzede Öğreniyorum: Kışın Renkleri", EtkinlikTuru.Atolye, goztepe, turkResmi, 2026, 12, 19, 11, 0, 60, 15, 300);
            Etk("Çocuk ve Mimarlık Atölyesi", EtkinlikTuru.Atolye, mistral, null, 2026, 12, 26, 12, 0, 90, 12, 300);
            var renklerinSesi = Etk("Aileyle Keşif: Renklerin Sesi", EtkinlikTuru.Atolye, mistral, lumina, 2026, 12, 27, 14, 0, 60, 8, 250);
            Etk("Müzede Öğreniyorum: Kışın Renkleri", EtkinlikTuru.Atolye, goztepe, turkResmi, 2027, 1, 2, 11, 0, 60, 15, 300);

            // Urla
            var mitlerinDili = Etk("Rehberli Sergi Turu: Mitlerin Dili, Sanatın İzleri", EtkinlikTuru.RehberliTur, urla, koleksiyon, 2026, 12, 23, 17, 0, 60, 20, 400);

            // Lumina sergisi: çarşamba söyleşileri ve cuma öğle turları
            var soylesi1 = Etk("Renk Söyleşileri", EtkinlikTuru.Soylesi, mistral, lumina, 2026, 12, 16, 17, 0, 60, 60, 150);
            Etk("Renk Söyleşileri", EtkinlikTuru.Soylesi, mistral, lumina, 2026, 12, 23, 17, 0, 60, 60, 150);
            Etk("Renk Söyleşileri", EtkinlikTuru.Soylesi, mistral, lumina, 2026, 12, 30, 17, 0, 60, 60, 150);
            Etk("Renk Söyleşileri", EtkinlikTuru.Soylesi, mistral, lumina, 2027, 1, 6, 17, 0, 60, 60, 150);
            Etk("Sanat Molası: Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, mistral, lumina, 2026, 12, 18, 12, 30, 45, 20, 400);
            Etk("Sanat Molası: Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, mistral, lumina, 2026, 12, 25, 12, 30, 45, 20, 400);
            Etk("Sanat Molası: Rehberli Sergi Turu", EtkinlikTuru.RehberliTur, mistral, lumina, 2027, 1, 8, 12, 30, 45, 20, 400);

            context.Etkinlikler.AddRange(etkinlikler);

            // ===================== ZİYARETÇİLER (hayali) =====================
            var ziyaretciler = new List<Ziyaretci>
            {
                new Ziyaretci { Ad = "Deniz", Soyad = "Aydın", Telefon = "0532 000 00 01", Email = "deniz.aydin@ornek.com", BultenAbonesi = true },
                new Ziyaretci { Ad = "Elif", Soyad = "Kaya", Telefon = "0532 000 00 02", Email = "elif.kaya@ornek.com", OgrenciMi = true },
                new Ziyaretci { Ad = "Mert", Soyad = "Demir", Telefon = "0532 000 00 03", OgrenciMi = true, BultenAbonesi = true },
                new Ziyaretci { Ad = "Zeynep", Soyad = "Çelik", Telefon = "0532 000 00 04", Email = "zeynep.celik@ornek.com", MuzeKartVarMi = true },
                new Ziyaretci { Ad = "Can", Soyad = "Yıldız", Telefon = "0532 000 00 05" },
                new Ziyaretci { Ad = "Ayşe", Soyad = "Şahin", Telefon = "0532 000 00 06", Email = "ayse.sahin@ornek.com", BultenAbonesi = true },
                new Ziyaretci { Ad = "Burak", Soyad = "Arslan", Telefon = "0532 000 00 07", OgrenciMi = true },
                new Ziyaretci { Ad = "Selin", Soyad = "Koç", Telefon = "0532 000 00 08", MuzeKartVarMi = true, BultenAbonesi = true },
                new Ziyaretci { Ad = "Emre", Soyad = "Öztürk", Telefon = "0532 000 00 09", Email = "emre.ozturk@ornek.com" },
                new Ziyaretci { Ad = "Ece", Soyad = "Polat", Telefon = "0532 000 00 10", OgrenciMi = true }
            };
            context.Ziyaretciler.AddRange(ziyaretciler);

            // ===================== PERSONEL (hayali) =====================
            context.Personeller.AddRange(
                new Personel { Ad = "Sistem", Soyad = "Yöneticisi", KullaniciAdi = "admin", SifreHash = Admin123Hash, Rol = PersonelRolu.Yonetici },
                new Personel { Ad = "Gişe", Soyad = "Görevlisi", KullaniciAdi = "gise1", SifreHash = Gise123Hash, Rol = PersonelRolu.GiseGorevlisi }
            );

            // ===================== SATILMIŞ BİLETLER =====================
            // Ana panel grafikleri ve raporlar boş görünmesin diye bazı etkinliklere bilet satılmış.
            // Ziyaretçi öğrenciyse öğrenci bileti, müzekartı varsa müzekart bileti, değilse tam bilet.
            // Fiyat, BiletFabrikasi'nın ürettiği nesnenin FiyatHesapla() metoduyla hesaplanır (çok biçimlilik).
            var biletler = new List<Bilet>();

            void BiletSat(Etkinlik etkinlik, int adet)
            {
                for (int i = 0; i < adet; i++)
                {
                    Ziyaretci z = ziyaretciler[(biletler.Count + i) % ziyaretciler.Count];
                    BiletTuru tur = z.OgrenciMi ? BiletTuru.Ogrenci
                                  : z.MuzeKartVarMi ? BiletTuru.MuzeKart
                                  : BiletTuru.Tam;

                    Bilet bilet = BiletFabrikasi.Olustur(tur);
                    bilet.Etkinlik = etkinlik;
                    bilet.Ziyaretci = z;
                    bilet.Fiyat = bilet.FiyatHesapla(etkinlik.Ucret);
                    bilet.SatanPersonel = "gise1";

                    DateTime satis = etkinlik.Tarih.Date.AddDays(-(i % 5) - 1).AddHours(11 + i % 6);
                    bilet.SatisTarihi = satis < DateTime.Now ? satis : DateTime.Now;

                    biletler.Add(bilet);
                }
            }

            BiletSat(kisinRenkleri, 11);
            BiletSat(mimarlik1, 9);
            BiletSat(mimarlik2, 12);      // Kontenjan: 12 -> DOLU
            BiletSat(kasifler, 16);
            BiletSat(goztepeTur1, 14);
            BiletSat(oryantiring, 9);
            BiletSat(soylesi1, 25);
            BiletSat(goztepeTur2, 4);
            BiletSat(mitlerinDili, 6);
            BiletSat(renklerinSesi, 8);   // Kontenjan: 8 -> DOLU (sunumda kontenjan uyarısını göstermek için)

            context.Biletler.AddRange(biletler);

            // Hepsi tek seferde, tek bir işlem (transaction) içinde veritabanına yazılır.
            context.SaveChanges();
        }
    }
}
