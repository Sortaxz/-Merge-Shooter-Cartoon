# İlerleme, ekonomi ve gönüllü dönüş

**Varsayım.** Altın yerel kampanya cüzdanı, başlangıç sıfır. İlk zafer tablosu [içerikte](Icerik.md). Kayıp, tekrar ve öldürme 0 altın. Her kampanya ustalık kartı bir kez 15 altın; maksimum 45. Birincil ilerleme başarı grafiğinden gelir, beceri/zafer ile açılır. Hiçbir ana bölüm kit gerektirmez. Kitler kalıcı, etkileri her tur başında sıfırlanır; bir turda en çok biri seçilebilir. Savaş içi geçici tier üretimi yeni bölümde sıfırlanır. Gems alanı eski kayıt uyumluluğu için saklanır.

| Hedef / işlem | Girdi | Çıkış | Ne zaman |
|---|---:|---|---|
| L01–02 | 0 | 30+35=65 | Birinci veya ikinci normal oturum |
| İkmal kiti | 60 | Bir turda bir kez kapanan hattı 2 sn sonra boş aç, yön değiştirmiş veya sahneden çıkmış düşman geri gelmez | L02 zaferi; alımdan sonra bakiye 5 |
| Yedek kiti | 80 | Bir turda bir kez boş grid slotuna T1; doluysa eylem kullanılmış sayılmaz | L02 zaferi; yalnız bunu isteyen L03’te 105−80=25, ilk kiti alan L04’te 150−60−80=10 |
| L01–05 | 0 | 200 | İki kit sonrası 60, ustalık hariç |
| L06–10 | 0 | 350 | Kampanya toplamı 550, iki kit sonrası 410 |
| Ücretsiz üç görsel renk | Her biri 90 | Kalıcı renk; L05, L07 ve L10 zaferi kapıları | İki kitli oyuncu L06, L08 ve L10’da alabilir; kalan 140, ustalıkla 185 |
| C03/C05/C10 | 0 | Her birinde bir kez amblem parçası | Üçüncü parçayla bir ücretsiz amblem; rekor tekrarında para yok |

Normal oturum 5–8 dk, iki standart deneme ile menü zamanı varsayımı. Kesirli beklenen deneme sayısı n/p, oturum hesabı yukarı yuvarlama. Bu model denemeleri bağımsızlaştırılmış varsayar, öğrenmeyle değişir.

| Oyuncu | Deneme / oturum, kazanma | L02 / L05 / final tahmini oturum | Harcama örneği |
|---|---|---|---|
| Yeni | 2, %55 | 2 / 5 / 10 | L02 kit, L04 yedek; kısa oturumda ilk kit gelmezse öğretim incelenir |
| Ortalama | 3, %75 | 1 / 3 / 5 | L03’te yedek veya L04’te ikisi |
| Deneyimli | 4, %90 | 1 / 2 / 3 | Güç aracı almadan final; 550 altın, ustalıkla 595 |

Tıkanma testi: üç kayıptan sonra ücretsiz hint, daha uzun hazırlık ve kaynak bölümü tekrar et. Altın talep etme. Bir kit baskınlaşırsa (aynı kit ≥%75 seçim ve benzer oyuncularda ≥15 puan avantaj) ilk parametre onarım gecikmesi veya yedek stok etkisi. Yenilenebilir ödül veya ücretli güce ihtiyaç yaratılmaz. Finalde kalan 140–185 altın kasıtlı tampon; eşitsiz gelecekteki fiyat tasarımını teşvik etmemesi için bakiye dağılımı takip edilir. Ödül anahtarı profileId+levelId+firstClear, kart için profileId+cardId; bakiye, sahiplik, sonuç, unlock tek yerel işlem. Aynı kaydın tekrar yazılması ve iki tıklama tek işlem, eksi bakiye reddedilir. Her harcama kalıcı kimlikli ve sabit katalog revizyonlu.

## Geri dönüş

| Neden | İlk sürüm | İş / maliyet sürücüsü | Gönüllü ilgi hipotezi |
|---|---|---|---|
| Aynı çatışmayı daha temiz çöz | L01 ≥2 hat, L05 ≥4 hat, L10 bossu zayıflık penceresinde yen; ilkinde 15 altın | Durum sayacı, kart, tek ödül, her hedefe iki kayıtlı çözüm; 3–5 kişi-gün varsayım | Kartı görenlerin ≥%20’si 7 günde bir kart koşusu başlatır; kart tamamlama ayrıca. |
| Tanıdık haritayı başka sırayla çöz | C03/C05/C10 sabit yeniden eşleme, amblem ve kişisel rekor | Deterministik schedule, metadata ve ayrı denge koşusu; 4–7 kişi-gün | L05’i geçenlerin ≥%15’i 7 gün içinde C koşusu başlatır; ikinci deneme / ilk başlayan. |
| Görsel koleksiyonu tamamla | Üç ücretsiz renk ve amblemin savaşta görünümü, kalıcı seçim | Renk kontrastı, sahne önizleme, save, UI ve lisans; 3–6 kişi-gün | Koleksiyonu açanların ≥%25’i 7 günde donatır ve bir savaşta kullanır. |

Bildirim ve süre baskısı gerekmiyor. L10 sonrası içerik grupları mevcut [100 bölüm planındaki](../../LEVELS_100_DESIGN_PLAN.md) 11–30 zırh/yan yol, 31–60 grup ve çevre tehlikesi, 61–80 doktrin/teknoloji, 81–100 sefer/boss karışımı. Her 10’lu paket kendi iki kazanma yolu, referans performansı ve ek onboarding ile kabul edilir. Bugünkü kayıt levelId→clear/best, unlock grafiği sabit kimlikle, ordinal yalnız sunum, tamamlanan ödül kimlikleri değişmez. Legacy gameplayId→L01…L10 alias tablosu varlık GUID eşlemesine göre oluşturulur; ör. Level_05_Troll_MiniBoss→L05. Çakışmada katalog doğrulaması hata. Durum composition schemaVersion, revision, contentVersion ve profileId içerir; kaldırılmış seviye arşivde, yeni bağlantı yalnız açık önkoşuldan türetilir. Gelecekte bulutta harcanabilir bakiye birleştirilmez, aynı profil için otorite ve işlem kimlikleri uzlaştırılır. Yeni sürüm eski kaydı yedekleyip göç ettirir; daha yeni sürüm kaydını eski uygulama salt okunur hata ile korur.

