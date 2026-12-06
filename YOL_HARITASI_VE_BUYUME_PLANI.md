# Merge Shooter Cartoon — Sıralı Yol Haritası, Teknik Eşleştirme ve Büyüme Planı

**Oluşturulma / Güncelleme Tarihi:** 6 Aralık 2026  
**Amaç:** [`PROJE_DURUM_VE_GELISTIRME_RAPORU.md`](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) içindeki tüm teknik bulguları (`B01–B16`, `İ00–İ10`, `Aşama A–D`) ve [`YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md`](YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md) kapsamındaki 13 yeni özelliği tek bir sıralı planda, kredi maliyetini koruyan yapay zekâ model atamalarıyla birleştirmek.

> **TEK YETKİLİ YÜRÜTME KAYNAĞI VE AKTİF DURUM**
> * **Şu Anki Sıradaki Aşama / İşlem:** **Bölüm 4 — Madde 20** (`[Aşama 1.5]` Çift Katmanlı Yeni Para Sistemi: Yenilgide sıfırlanan `RunGold` ile kalıcı `MetaGold`/`Gems` ayrımını `CurrencyManager` ve `EconomySettingsSO` üzerine kur)
> * **Önerilen Model:** `Gemini 4 Neon (Medium)`
> * **Yapay Zekâ Talimatı:** Kullanıcı *"sıradaki aşama nedir?"* dediğinde bu kutudaki (ve Bölüm 3'teki `Kesin Yürütme Sırası` listesindeki `[ ]` işaretli ilk) maddeyi, aşamasını ve modelini söyle. Kullanıcı *"yap"* dediğinde doğrudan o tek maddeyi uygula, `[x]` yap, bu kutuyu bir sonraki `[ ]` maddeye güncelle ve [`PROJE_DURUM_VE_GELISTIRME_RAPORU.md`](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) dosyasını da senkronize et.

---

## 0. Başlangıç Durumu (Tamamlananlar)

- [x] **Çekirdek Oynanış & Kabul Testleri (29/29):** 12 slotlu `MergeGrid` + 6 koridorlu `ActiveTowersBG`, sürükle-bırak/takas/merge, `TowerBeamEffect`, dinamik dalga ve süre sayacı, Victory/Defeat popupları, `CurrencyManager` ve `EconomySettingsSO` oluşturuldu (`B07, B08, B09, B10, B11` büyük ölçüde giderildi; Aşama 1.1'de son kez doğrulanacak).
- [x] **B01 — Yeni Cihazda Bulut Kaydı Yükleme:** `DefaultSaveSystem.LoadAsync` üzerindeki yerel `Exists` ön engeli kaldırıldı.
- [x] **B03 — Kapanış Kaydı Ağ Bağımlılığı:** `SaveManager.SaveGameAsync` içine eşzamanlı kayıt kilidi, 1.5 sn zaman aşımı ve `OnApplicationQuit` anında senkron yerel disk kaydı eklendi.
- [x] **B16 (Kısmi) — Build Sahne Listesi:** `ProjectSettings/EditorBuildSettings.asset` içine `Assets/Scenes/Trail.unity` eklendi.

---

## 1. Stratejik Konumlandırma: Bizi Diğer Merge Oyunlarından Ne Ayıracak?

1. **Aktif 6 Koridorlu Taktik Savunma:** Boş kalan veya kulesi düşen koridor kalıcı olarak yıkılır (`ActiveSlot` kapanır). Kule sürüklenirken ateşin kesilmesi, oyuncuya sürekli aktif taktik kararlar aldırır.
2. **Üçlü Güçlenme Döngüsü (Merge + Kalkan/Upgrade + Geri Dönüşüm):** Sadece şansa bağlı birleştirme yerine seçili kuleyi yükseltme (`UpgradeBtn`), tıkanıklıkta geri dönüştürüp altına çevirme (`TrashBtn`) ve Anti-Deadlock kule teklifi.
3. **Kısa, Tempolu ve Adrenalinli Bölümler (45–95 sn):** Erken dalga temizleme temposu, son 10 saniye gerilimi ve sağlam kalan koridor başına katlanan yıldız/altın ödülü.

---

## 2. `PROJE_DURUM_VE_GELISTIRME_RAPORU.md` Eşleştirme Tablosu

Aşağıdaki tablo, rapordaki tüm teknik bulguların (`B01–B16`) ve aşamaların (`Aşama A–D`, `İ00–İ10`) bu yol haritasında **ne zaman ve hangi maddede** yapılacağını gösterir:

| Rapor Kodu | Konu | Bu Plandaki Yeri | Durum |
| :--- | :--- | :--- | :--- |
| **İ00 / B07–B11** | Başlangıç doğrulaması, düşman durma, aktif alan, dalga, ekonomi, mermi | **Aşama 1 — Madde 1** | Tamamlandı (34/34 test geçti) |
| **B01, B03** | Bulut yükleme engeli ve kapanışta yerel kayıt garantisi | **Bölüm 0** (Düzeltildi) | Tamamlandı (46/46 test geçti) |
| **B02, B04, B15** | Hesap ayrımı, bozuk kayıt/yedek kurtarma, şifreleme bütünlüğü (`İ01`) | **Aşama 1 — Madde 2** | Tamamlandı (46/46 test geçti) |
| **B05** | Güvenli birleştirme: max tier, eşitlik ve rollback koruması (`İ04`) | **Aşama 1 — Madde 3** | Tamamlandı (40/40 kabul testi geçti) |
| **B06, B12, B13** | Ekran oranı/koordinat tutarlılığı, Factory temizliği, tek slot doluluk kuralı (`İ02, İ03`) | **Aşama 1 — Madde 4** | Tamamlandı (43/43 kabul testi geçti) |
| **İ06** | Sahneyi / ilerlemeyi `PlayerData` ile kaydetme ve geri kurma | **Aşama 1 — Madde 5** | Tamamlandı (45/45 kabul testi geçti) |
| **B14, B16** | Giriş başlatma/UI kilidi, platform sembolleri ve mobil build (`İ09`) | **Aşama 1 — Madde 6** (ilk build) & **Aşama 5 — Madde 18** (yayın) | Madde 6 tamamlandı (59/59 test + Android APK geçti); Madde 18 açık |
| **Aşama B / İ07–İ08** | Sürtünmesiz açılış, öğretici, görsel/işitsel geri bildirim (SFX/VFX) | **Aşama 2 — Madde 7–9** | Yapılacak |
| **Aşama C / Bölüm 8.1** | Koridor tehlike öngörüsü, kule rolleri (`ApplySlow`/AoE), boss mekanikleri | **Aşama 3 — Madde 10–12** | Yapılacak |
| **Bölüm 8.5 / İ08** | Kalıcı meta yükseltme, günlük görevler, Seviye 11–100 açılımı | **Aşama 4 — Madde 13–15** | Yapılacak |
| **Aşama D / İ09–İ10** | Ödüllü reklamlar, IAP/kozmetik, Firebase Analytics, cihaz & uzun oturum testi | **Aşama 5 — Madde 16–19** | Yapılacak |

---

## 2.5. Yapay Zekâ Model Seçim ve Kredi Optimizasyon Politikası

Kredi maliyetini minimumda tutup kod kalitesini korumak için her maddeye işin zorluğuna göre **Gemini 4 Hydrogen** (token fiyatı Neon'un yarısı; günlük ve hızlı kodlama) veya **Gemini 4 Neon** (karmaşık mimari ve yüksek doğruluk) atanmıştır:

| Model & Seviye | Kredi Maliyeti | Ne Zaman Kullanılır? |
| :--- | :--- | :--- |
| **Gemini 4 Hydrogen (Low)** | En Düşük | Test koşusu, basit UI/ayar/veri bağlama, prefab/asset kontrolü, rutin düzenlemeler. |
| **Gemini 4 Hydrogen (Medium)** | Düşük | Standart Unity ekranları, basit kontrolcüler, skin uygulama, günlük görev, oto-yükseltme. |
| **Gemini 4 Hydrogen (High)** | Orta-Düşük | Net şartnamesi olan çok dosyalı oynanış özellikleri (dinamik slotlar, yetenek kartları, rütbe, dalgalar). |
| **Gemini 4 Neon (Medium)** | Orta *(En İyi Fiyat/Performans)* | Zor mimari/ekonomi/durum yönetimi (Çift katmanlı para, güvenli merge, `PlayerData` restore, Silah Atölyesi). *Not: `Hydrogen (Extra High)` yerine her zaman `Neon (Medium)` seçilir; daha yüksek doğrulukta ve daha az kredi harcar.* |
| **Gemini 4 Neon (High)** | Yüksek *(Sınırlı Kullanım)* | Veri kaybı veya gerçek para riski taşıyan kritik işler (B02/B04 bulut-yerel çakışma, IAP/Billing, cihaz/bellek profili). |
| **Gemini 4 Neon (Extra High)** | Çok Yüksek *(Varsayılan Atanmaz)* | Yalnızca `Neon (High)` ile çözülemeyen çok karmaşık bir bug/senkronizasyon tıkanıklığında acil yükseltme olarak kullanılır. |

---

## 3. Sıralı Uygulama Güzergâhı (Adım Adım İş Listesi)

> **Kural (Otomatik Sıra):** Kullanıcı ayrıca madde numarası belirtmeden *"sıradaki işlemi yap"* dediğinde, yapay zekâ aşağıdaki **Kesin Yürütme Sırası** listesindeki `[ ]` işaretli ilk maddeyi seçip uygular. Her madde tek başına uygulanır, derlenir, kabul testleri çalıştırılır. Değişiklik tamamlandığında hem bu dosya (`YOL_HARITASI_VE_BUYUME_PLANI.md`, ilgili madde `[x]` yapılır) hem de [`PROJE_DURUM_VE_GELISTIRME_RAPORU.md`](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) (ilgili `B` maddesinin durum notu ve devir notu) birlikte güncellenir.
>
> **Kesin Yürütme Sırası:** `1 → 2 → 3 → 4 → 5 → 6 → 20 → 7 → 8 → 9 → 21 → 10 → 11 → 12 → 22 → 23 → 24 → 13 → 14 → 15 → 25 → 26 → 27 → 16 → 17 → 28 → 29 → 18 → 19`

### AŞAMA 1 — Teknik Temel ve Veri Güvenliği (Rapor: Aşama A / İ00–İ06) — *Öncelik: P0*
*Hedef: Çalışan kodu sabitlemek, tüm veri kaybı/çökme risklerini kapatmak ve mobil cihazda ilk çalışan build'i almak.*

- [x] **1. Mevcut Çalışma Alanını ve Son Düzeltmeleri Doğrula (`İ00`, `B01, B03, B07–B11`)** — `Model: Gemini 4 Hydrogen (Low)`
  * Commit edilmemiş `EconomySettingsSO`, `SetupEconomyAssetsEditor`, `TowerData_01..10`, `EnemyData_01..10`, `TowerUpgradeController`, `GameManager` teklif havuzu (`RollNextBuyOffer`), `Tower1..10_Prefab` ve yeni `SaveSystem` (`B01, B03`) değişikliklerini Unity Play Mode'da test et.
  * `MergeShooterAcceptanceTests.cs` (29/29) testlerinin tamamının geçtiğini doğrula ve temiz bir commit al.
- [x] **2. Kayıt Dayanıklılığı, Hesap Ayrımı ve Yedekten Kurtarma (`İ01`, `B02, B04, B15`)** — `Model: Gemini 4 Neon (High)`
  * Yerel kayıt dosyalarını kullanıcı kimliğine (`PlayerId`) göre ayır (`PlayerData_{uid}.save`) ve bulut/yerel çakışmasında tarih/revizyon karşılaştırması ekle (`B02`).
  * `DiskSaveStorage` içinde bozuk Base64/JSON veya kesik dosya okunduğunda otomatik `.bak` yedeğinden kurtarma ve bozuk dosyayı karantinaya alma akışını ekle (`B04, B15`).
- [x] **3. Güvenli Birleştirme (Merge) Korumaları (`İ04`, `B05`)** — `Model: Gemini 4 Neon (Medium)`
  * `GameManager.MergeTowers` içinde maksimum tier (`Tier 10`) kontrolü, iki kulenin tier eşitliği doğrulaması ve yeni kule başarıyla üretilmeden eski kulelerin silinmemesi (rollback garantisi) ekle.
- [x] **4. Savaş Koordinatı, Tek Slot Kuralı ve Factory Temizliği (`İ02, İ03`, `B06, B12, B13`)** — `Model: Gemini 4 Neon (Medium)`
  * Farklı ekran oranlarında (9:16, 9:19.5, 9:20) kule/düşman menzil ve hız tutarlılığını doğrula, gerekirse ortak koordinat ölçeğine sabitle (`B06`).
  * `GameManager.IsSlotEmpty` ve `GameFactory.IsSlotEmpty` doluluk kurallarını tek ortak kuralda birleştir (`B13`).
  * Ölüm ve merge sonrasında `GameFactory` listelerinden pasif/silinmiş birimlerin temizlenmesini bağla (`B12`).
- [x] **5. İlerleme ve Sahne Durumunu `PlayerData` ile Geri Kurma (`İ06`)** — `Model: Gemini 4 Neon (Medium)`
  * `HighestUnlockedLevel`, bölüm yıldızları, bakiye (`Gold`/`Gems`) ve kalıcı yükseltmeleri `PlayerData` üzerinden kaydet ve oyun açılışında otomatik geri yükle.
- [x] **6. Giriş Kilidi ve İlk Hedef Platform Build'i (`İ09`, `B14, B16`)** — `Model: Gemini 4 Hydrogen (High)`
  * `AuthenticationManager` / `FirebaseAuthenticationService` içinde tek paylaşılan `InitializeAsync` Task'ı ve kayıt yüklenene kadar UI işlem kilidi ekle (`B14`).
  * Hedef mobil platform (Android/iOS) için `FIREBASE_ENABLED` derleme sembolünü tanımla ve ilk temiz test build'ini al (`B16`).

**Aşama 1 Çıkış Ölçütü:** Oyun hedef cihazda hatasız açılıyor, 29+ kabul testi geçiyor, kapatıp açınca ilerleme/bakiye kaybolmuyor.

> **Aşama 1 Sonrası Zorunlu Geçiş:** Madde 6 tamamlandığında Aşama 2'ye geçmeden önce Bölüm 4'teki **Madde 20 (`[Aşama 1.5]` Çift Katmanlı Yeni Para Sistemi)** uygulanır, ardından Madde 7 ile devam edilir.

---

### AŞAMA 2 — İlk 30 Saniye Çekiciliği (Rapor: Aşama B–C / İ07–İ08) — *Öncelik: P1*
*Hedef: Oyuncuyu ilk 30 saniyede yakalamak ve D1 Retention ≥ %35 seviyesine taşımak.*

- [ ] **7. Sürtünmesiz İlk Açılış (Zero-Friction First Open)** — `Model: Gemini 4 Hydrogen (Medium)`
  * İlk açılışta Login duvarı gösterme; otomatik **Misafir (Guest)** oturumuyla doğrudan **Seviye 1**'e sok. Sosyal hesap bağlamayı Ayarlar veya Seviye 3 sonrası ödüllü (örn. +50 Elmas) seçeneğe al.
- [ ] **8. Etkileşimli Mikro-Öğretici (Seviye 1 & 2)** — `Model: Gemini 4 Hydrogen (High)`
  * Uzun metin popup'ları yerine el/ok animasyonuyla: (1) Kuleyi üstteki `ActiveSlot`'a sürükle, (2) Seviye 2'de iki Tier-1 kuleyi birleştir (`Merge`), (3) `BuyBtn` ile yeni kule al.
- [ ] **9. Görsel ve İşitsel Tatmin (Game Feel, SFX & VFX)** — `Model: Gemini 4 Hydrogen (Medium)`
  * Merge anında parıltı VFX + tatmin edici SFX, düşman vuruşlarında hasar/kritik/blok `FloatingText`, boss gelişinde kısa ekran titremesi ve sürükleme sırasında geçerli/merge edilebilir slot vurgusu ekle.
  * Ayarlar ekranına müzik, SFX ve titreşim tercihlerini bağla.

**Aşama 2 Çıkış Ölçütü:** Oyunu ilk kez açan biri hiçbir açıklama almadan Seviye 1 ve 2'yi oynayıp tamamlayabiliyor.

> **Aşama 2 Sonrası Zorunlu Geçiş:** Madde 9 tamamlandığında Bölüm 4'teki **Madde 21 (`[Aşama 2]` Dinamik Slot Artma/Azalma)** uygulanır, ardından Madde 10 ile devam edilir.

---

### AŞAMA 3 — Türden Ayrıştıran Taktik Derinlik (Rapor: Aşama C / Bölüm 8.1) — *Öncelik: P1*
*Hedef: Oyunu sıradan merge oyunlarından ayırmak ve D7 Retention ≥ %12 sağlamak.*

- [ ] **10. Koridor Tehlike Öngörüsü (Lane Telegraphing)** — `Model: Gemini 4 Hydrogen (Medium)`
  * Her koridorun (`EnemyRoads_0..5`) üst kenarında 2–3 sn önceden gelecek düşman tipini (Hızlı Koşucu / Zırhlı Tank / Boss) gösteren uyarı ikonu ekle.
- [ ] **11. Kule Rolleri ve Sinerji** — `Model: Gemini 4 Hydrogen (High)`
  * Mevcut `EnemyMovementController.ApplySlow` altyapısını bağlayarak en az 3 belirgin kule rolü oluştur: **Yavaşlatıcı (Buz/Şok)**, **Alan Hasarı (Topçu/Havan)** ve **Zırh Delici (Keskin Nişancı/Plazma)**.
- [ ] **12. Gerçek Boss ve Mini-Boss Mekanikleri (Seviye 5 & 10)** — `Model: Gemini 4 Hydrogen (High)`
  * 5. ve 10. seviye boss'larına periyodik zırh kalkanı, kısa süreli hızlanma veya zayıflık penceresi gibi özel davranışlar ekle.

**Aşama 3 Çıkış Ölçütü:** Oyuncu zorlandığı bir bölümü kule yerlerini ve rollerini taktiksel olarak değiştirerek geçebiliyor.

> **Aşama 3 Sonrası Zorunlu Geçiş:** Madde 12 tamamlandığında Bölüm 4'teki **Madde 22 → 23 → 24** uygulanır, ardından Madde 13 ile devam edilir.

---

### AŞAMA 4 — Kalıcılık ve Meta İlerleme (Rapor: Bölüm 8.5 / İ08) — *Öncelik: P2*
*Hedef: Bölüm dışı geri dönüş sebepleri yaratmak ve Elmas (`Gems`) ekonomisine gerçek anlam kazandırmak.*

- [ ] **13. Bölümler Arası Kalıcı Kule Geliştirme (`Upgrade` / `Shop` Ekranı)** — `Model: Gemini 4 Hydrogen (High)`
  * Kazanılan Altın ve Elmasların bölüm dışında da kalıcı güç/kart açılımı sağlaması için kalıcı geliştirme ekranını bağla.
- [ ] **14. Günlük Ödül ve Mini Görevler (Daily Quests)** — `Model: Gemini 4 Hydrogen (Medium)`
  * "50 Düşman Yok Et", "10 Merge Yap", "3 Yıldızla Bölüm Geç" gibi günlük görevlerle düzenli elmas kazanımı ve geri dönüş döngüsü kur.
- [ ] **15. Seviye 11–100 Kademeli İçerik Açılımı** — `Model: Gemini 4 Hydrogen (Low)`
  * İlk 10 bölüm cihazda dengelendikten sonra [`LEVELS_100_MASTER_DATA.json`](LEVELS_100_MASTER_DATA.json) içindeki 2. ve 3. dünyaları (Seviye 11–30) kademeli olarak oyuna aç.

> **Aşama 4 Sonrası Zorunlu Geçiş:** Madde 15 tamamlandığında Bölüm 4'teki **Madde 25 → 26 → 27** uygulanır, ardından Madde 16 ile devam edilir.

---

### AŞAMA 5 — Para Kazanma, Analitik ve Yayına Hazırlık (Rapor: Aşama D / İ09–İ10) — *Öncelik: P2/P3*
*Hedef: Pay-to-Win duvarı örmeden sürdürülebilir gelir üretmek ve mağaza yayınına hazır olmak.*

- [ ] **16. Ödüllü Reklamlar (Rewarded Video Ads)** — `Model: Gemini 4 Hydrogen (High)`
  * Zafer ekranında **2x Altın**, yenilgide tek seferlik **Son Şans / Canlandırma (+15 sn & koridor kurtarma)** ve acil durumda **Ücretsiz Kule Teklifi** noktalarını bağla.
- [ ] **17. Uygulama İçi Satın Alma (IAP) ve Kozmetik** — `Model: Gemini 4 Neon (High)`
  * **No-Ads Paketi**, Seviye 3 sonrası tek seferlik **Başlangıç Paketi (Starter Bundle)** ve [`Docs/Yayin-Plani/Ticari.md`](Docs/Yayin-Plani/Ticari.md) kapsamındaki **Karakol Atölyesi** kozmetik kule setlerini bağla.

> **Aşama 5 İçi Geçiş:** Madde 17 tamamlandığında Madde 18'e geçmeden önce Bölüm 4'teki **Madde 28 → 29** uygulanır, ardından Madde 18 ve 19 ile yayın paketine geçilir.

- [ ] **18. Sosyal Giriş SDK'ları ve Firebase Analytics Hunisi (`İ09`)** — `Model: Gemini 4 Neon (Medium)`
  * Google/Apple gerçek cihaz giriş token akışlarını tamamla.
  * `level_start`, `level_complete`, `level_fail` (`TimeOut`/`AllLanesLost`), `ad_rewarded_watched` ve `iap_purchase` olaylarını Firebase Analytics'e gönder.
- [ ] **19. Performans, Uzun Oturum ve Yayın Kabul Testi (`İ10`)** — `Model: Gemini 4 Neon (High)`
  * 15–30 dakikalık kesintisiz oturumda bellek/FPS/object pool izlemesi yap, farklı cihazlarda kayıt kurtarma ve ödeme/restore senaryolarını doğrulayarak yayın paketini (AAB/IPA) çıkar.

---

## 4. Yeni Özellik Genişleme Planı (Mevcut Fazlara Entegre — Madde 20–29)

> **Kaynak Doküman:** Tüm yeni özelliklerin oyun türüne uygunluk analizi, teknik mimarisi ve denge kuralları [`YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md`](YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md) dosyasında detaylandırılmıştır. Aşağıdaki maddeler yukarıdaki **Aşama 1–5** sırasını bozmadan ilgili fazların içine veya hemen sonrasına takılacak şekilde planlanmıştır.

- [ ] **20. [Aşama 1.5] Çift Katmanlı Yeni Para Sistemi (Yenilgide Sıfırlanan Savaş Altını + Kalıcı Meta Para)** — `Model: Gemini 4 Neon (Medium)`
  * Mevcut tek havuzlu altın yapısını değiştir: bölüm içinde bot öldürdükçe artan ve yenilgide sıfırlanan `RunGold` (Savaş Altını) ile zafer/görev/rütbe üzerinden biriken kalıcı `MetaGold`/`Gems` ayrımını `CurrencyManager` ve `EconomySettingsSO` üzerine kur.
- [ ] **21. [Aşama 2] Seviyeye Entegre Dinamik Slot Artma / Azalma** — `Model: Gemini 4 Hydrogen (High)`
  * `GameplayData` içine bölüm bazlı aktif koridor ve açık/kilitli grid slot sayısı ekle (Seviye 1–2'de sade başlangıç, ileri bölümlerde genişleyen tahta ve kilitli meydan okuma slotları).
- [ ] **22. [Aşama 3] Özel Yetenek Kartları (Ateş Topu, Havan, Ok Yağmuru, Buz Şoku)** — `Model: Gemini 4 Hydrogen (High)`
  * `AbilityCardDataSO` ve `AbilityCardManager` ile bölüm sırasında bekleme süreli/taktiksel aktif yetenek kartlarını savaş alanına ekle.
- [ ] **23. [Aşama 3] Seviyeye Entegre Ücretli Bot Gönderme ve Taktik Slot Artırma / Azaltma** — `Model: Gemini 4 Neon (Medium)`
  * Bölüm içi `RunGold` ile sınırlı sayıda ekstra ödüllü bot dalgası çağırma (sadece seviyeyi geçmeye yetecek kontrollü risk-ödül bütçesi) ile kilitli silah slotu açma / kullanılmayan slotu kapatıp güç yoğunlaştırma mekaniğini ekle.
- [ ] **24. [Aşama 3–4] Seviye 10+ İmza Bot Dalgaları** — `Model: Gemini 4 Hydrogen (Medium)`
  * 10. seviyeden sonra her dünya/bölüm için özel bot dalga desenleri (`WavePatternType`: Çift Kanat Baskını, Kalkanlı Konvoy, Bölünen Sürü) tanımla.
- [ ] **25. [Aşama 4] Rütbe Sistemi ve Rütbelere Özel Silahlar** — `Model: Gemini 4 Hydrogen (High)`
  * `RankDatabaseSO` ve `RankManager` ile 8 kademeli rütbe ilerlemesi (Er → General) ve rütbeye ulaşınca açılan özel mekanikli silahlar (`RequiredRankLevel`) ekle.
- [ ] **26. [Aşama 4] Silah Atölyesi (Kendi Silahını İnşa Etme) ve Atölye Silahıyla Oyuna Başlama** — `Model: Gemini 4 Neon (Medium)`
  * Gövde + Namlu + Çekirdek parçalarıyla modüler silah üretimi (`WeaponWorkshopController`) ve kuşanan atölye silahının her bölüm başında tahtada başlangıç silahı olarak doğmasını bağla.
- [ ] **27. [Aşama 4] Ordu Sekmesi (Asker Birimleri & Kalıcı Güç Yükseltmesi — Hibrit Model)** — `Model: Gemini 4 Hydrogen (High)`
  * Sabit silah/taret yapısını bozmadan "Ordu & Atölye" altında asker birlikleri ve kalıcı güç/seviye yükseltme sekmesini kademeli olarak ekle.
- [ ] **28. [Aşama 5] Silahlara Skin Sistemi (Kozmetik Özelleştirme)** — `Model: Gemini 4 Hydrogen (Medium)`
  * `TowerSkinDataSO` ve `TowerVisualController.ApplySkin` ile istatistik bozmayan silah görünümü + mermi/lazer renk temaları ekle.
- [ ] **29. [Aşama 5] Oto Yükseltme (Auto-Upgrade Yardımcısı)** — `Model: Gemini 4 Hydrogen (Medium)`
  * Yoğun dalgalarda aktif hattaki kuleleri otomatik yükselten aç/kapa yardımcı sistemi (`AutoUpgradeController`) ekle; ödüllü reklam veya No-Ads/VIP paketine bağla.
