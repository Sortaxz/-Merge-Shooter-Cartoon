# Merge Shooter Cartoon — Yeni Özellikler Tasarım, Uygunluk ve Faz Entegrasyon Planı

**Tarih:** 4 Aralık 2026  
**Kapsam:** Oyunun basitliğini ortadan kaldırmak, oyuncuya ve Merge/Tower Defense türüne yakın kalırken pazardaki benzer oyunlardan net biçimde ayrışmasını sağlamak üzere önerilen **13 yeni özelliğin** ürün uygunluk analizi, teknik/mimari tasarımı, denge riskleri ve mevcut yol haritasına (`YOL_HARITASI_VE_BUYUME_PLANI.md`) bozmadan entegrasyon planı.

---

## 1. Yönetici Özeti ve Stratejik Değerlendirme

Mevcut **Merge Shooter Cartoon** prototipi; 6 bağımsız koridorlu aktif savunma (`ActiveTowersBG`), 12 slotlu birleştirme ızgarası (`MergeGrid`), sürükleme sırasında ateşin kesilmesi ve zaman baskısı sayesinde zaten güçlü bir temel sunuyor. Önerilen yeni özellikler doğru sırada ve doğru ekonomi sınırlarıyla eklendiğinde oyunu *"sıradan bir merge kule oyunu"* olmaktan çıkarıp **"Kendi Silahını / Birliğini İnşa Ettiğin, Aktif Yetenek Kartlı, Yüksek Tansiyonlu Taktik Merge Shooter"** kategorisine taşır.

### Genel Uygunluk Kararı
* **Doğrudan Yüksek Değer (Çekirdek Farklılaştırıcılar):** Çift katmanlı yeni para sistemi (bölüm içi sıfırlanan savaş altını + kalıcı meta para), Seviyeye entegre dinamik slot sayısı, Özel yetenek kartları (Ateş Topu / Havan / Ok Yağmuru), Rütbe sistemi + Rütbeye özel silahlar, Seviye 10+ imza bot dalgaları.
* **Yüksek Gelir ve Uzun Vadeli Bağlılık (Meta & Monetization):** Silah Atölyesi (kendi silahını inşa etme + atölyedeki silahla oyuna başlama), Silah Skinleri, Oto Yükseltme (Auto-Upgrade).
* **Dikkatli Tasarım / Denge Kuralı Gerektirenler:**
  1. *Seviye kazanılmazsa paranın sıfırlanması:* Bölüm içi **Savaş Altını (Run Gold)** için mükemmel bir tasarım (oyunun sömürülmesini engeller ve gerilimi artırır); ancak oyuncunun **kalıcı meta ilerlemesi (Elmas / Hurda / Rütbe XP)** yenilgide sıfırlanmamalıdır, aksi halde oyuncu 2–3 yenilgide oyunu terk eder.
  2. *Ücretli bot gönderme ve slot artma/azaltma:* Oyuncunun sadece bölümü geçecek kadar kontrollü şekilde ekstra ödüllü bot dalgası çağırması ("Risk/Ödül Çağrısı") ve slot açma/kapatma mekaniği, **Pay-to-Win duvarı** gibi hissettirmeden bölüm içi Savaş Altını ile çalışan taktiksel bir karar olarak kurgulanmalıdır.
  3. *Sabit Silahlar vs. Asker / Ordu Sekmesi:* İki ayrı sanat ve kod hattı açmak yerine karar netleştirilmelidir (Bölüm 3'te Hibrit "Silahlı Asker + Atölye/Ordu" modeli önerilmiştir).

---

## 2. Özellik Bazlı Detaylı Analiz ve Teknik Entegrasyon Planı

### 2.1. Para Sisteminin Tamamen Değişmesi ve Yenilgide Sıfırlanan Savaş Parası
* **Oyuna Uygunluk:** **Çok Yüksek (Zorunlu Temel Değişiklik).** Mevcut tek havuzlu altın sistemi (`CurrencyManager.CurrentGold`) bölümler arası taşındığı için oyuncu kolay bölümlerde altın biriktirip sonraki bölümleri stratejisiz geçebilir.
* **Önerilen Yeni Mimari — Çift Katmanlı Ekonomi (Dual-Layer Economy):**
  1. **Savaş Altını (`RunGold` — Bölüm İçi Para):**
     * Her bölüm başında `GameplayData.StartingRunGold` ile başlar.
     * Düşman/bot öldürdükçe (`EnemyHealthController.OnDeath`) doğrudan `RunGold` artar.
     * Bölüm içinde kule satın alma (`BuyBtn`), kule yükseltme (`UpgradeBtn`), taktik slot açma ve ücretli bot/dalga çağırma yalnızca `RunGold` ile yapılır.
     * **Kritik Kural:** Bölüm kaybedilirse (`TriggerDefeat`) `RunGold` sıfırlanır. Bölüm kazanılırsa artan `RunGold` belirli bir oranda kalıcı **Hurda / Meta Kredi**ye dönüşerek oyuncuyu verimli oynamaya teşvik eder.
  2. **Kalıcı Meta Birimleri (`MetaGold` / `Gems` / `WorkshopParts`):**
     * Bölüm zaferi, yıldız bonusu, rütbe ödülü ve günlük görevlerden kazanılır.
     * Yenilgide **sıfırlanmaz**; Silah Atölyesi, Skin, Rütbe Silahı açma ve Ordu/Kalıcı yükseltmelerde harcanır.
* **Kod Entegrasyonu (`TAMAMLANDI — Faz 1 Adım 7`):** `CurrencyManager.cs` içine `RunGold` (oturum içi, diske yazılmaz, `ResetRunGold()` ile yenilgide sıfırlanır) ve `MetaGold` / `Gems` (kalıcı, `PlayerData` ile senkron) ayrımı eklendi. `EconomySettingsSO.cs` içine `runGoldToMetaConversionRate` ve `startingRunGold`, `GameplayData.cs` içine `startingRunGold` eklendi.
* **Durum:** **Tamamlandı** (`YOL_HARITASI_VE_BUYUME_PLANI.md` — **Faz 1 Adım 7**).

---

### 2.2. Seviyeye Entegre Slot Artma / Azalma (Dinamik Tahta & Koridor Yapısı)
* **Oyuna Uygunluk:** **Çok Yüksek.** Her bölümde aynı 12 grid + 6 aktif slotla oynamak bir süre sonra monotonlaşır. Dinamik slot sayısı hem öğreticiyi kolaylaştırır hem de ileri bölümlere bulmaca hissi katar.
* **Oynanış Tasarımı:**
  * **Seviye 1–2:** 3 aktif koridor + 6 grid slotu (oyuncu boğulmaz, odaklanır).
  * **Seviye 3–5:** 4–5 aktif koridor + 9 grid slotu.
  * **Seviye 6+:** 6 aktif koridor + 12 grid slotu.
  * **Özel Meydan Okuma Bölümleri (Slot Azalması):** Belirli bölümlerde 1–2 slot "Kilitli / Enkaz" başlar; oyuncu isterse dar alanda oynar isterse bölüm içi `RunGold` ödeyerek o slotu açar.
* **Kod Entegrasyonu:** `GameplayData.cs` içine `int activeLaneCount`, `int unlockedGridSlots`, `List<int> lockedSlotIndices` alanları eklenir. `GameManager.cs` bölüm yüklenirken (`LoadLevel`) sadece tanımlı slotları aktif eder ve kilitli slotlara "Kilit İkonu + Açma Maliyeti" UI katmanı bağlar.
* **Hedef Faz:** **Aşama 2 (İlk 30 Saniye & Seviye Akışı).**

---

### 2.3. Seviyeye Entegre Para Sistemi, Ücretli Bot Gönderme ve Taktik Slot Yönetimi
* **Oyuna Uygunluk:** **Yüksek (Doğru Dengeyle Çok Özgün Bir Farklılaştırıcı).**
* **Tasarım Mantığı:**
  * Oyuncu bir bölümde kuleleri güçlendirdikten sonra elinde fazla `RunGold` varsa veya süreyi/ödülü optimize etmek istiyorsa **"Taktik Çağrı (Ücretli Bot / Dalga Gönder)"** mekaniğini kullanabilir.
  * Bu mekanik **yalnızca ilgili seviyeyi geçmeye yetecek kontrollü bir limit** (`MaxPaidBotCallsPerLevel`, örn. bölüm başına en fazla 2–3 kez) içinde çalışır: Oyuncu `RunGold` harcayarak belirlediği koridora ekstra ödüllü (yüksek `RunGold` / yüksek skor bırakan) özel bot grubu çağırır; bu botları yok ederek bir üst kuleyi veya kilitli silah slotunu açacak bütçeyi hızla tamamlar.
  * Aynı panelde **Silah Slotu Artırma / Azaltma (Odak Modu):**
    * *Slot Artırma:* `RunGold` ile kilitli bir aktif/grid slotunu o bölüm için açar.
    * *Slot Azaltma (Güç Yoğunlaştırma):* İsteğe bağlı olarak kullanmadığı bir aktif slotu kapatarak kalan aktif slotlardaki kulelere +%15 atış hızı/hasar bonusu aktarır (yüksek ustalık stratejisi).
* **Kod Entegrasyonu:** `GameplayData.cs` içinde `PaidBotCallConfig` (çağrı bedeli, gelen bot tipi, ödül çarpanı, maksimum çağrı sayısı) ve `SlotExpansionCost` tanımlanır. `ActionAreaController.cs` veya yan taktik çubuk üzerinden tetiklenir.
* **Hedef Faz:** **Aşama 3 (Taktik Derinlik).**

---

### 2.4. Özel Yetenek Kartları (Ateş Topu, Havan, Ok Yağmuru vb.)
* **Oyuna Uygunluk:** **Çok Yüksek (En Güçlü Oyuncu Tutma ve Aksiyon Aracı).** Sadece kule sürükleyip beklemek yerine oyuncuya kritik anda savaşa doğrudan müdahale etme gücü verir.
* **Önerilen Başlangıç Kart Seti (4 Kart):**
  1. **Ateş Topu (Fireball):** Seçilen koridora veya en yoğun düşman grubuna yüksek alan hasarı (AoE) + yanma efekti.
  2. **Havan Topu (Mortar Strike):** Zırhlı tankların zırhını kıran (`Armor Shred`) ağır patlama.
  3. **Ok Yağmuru (Arrow Rain):** Tüm aktif koridorları yukarıdan aşağı tarayarak hızlı koşucuları temizler.
  4. **Buz Şoku (Frost Nova):** Mevcut `EnemyMovementController.ApplySlow` altyapısını kullanarak tüm düşmanları 4 sn %50 yavaşlatır.
* **Kullanım Dengesi:** Her kartın bekleme süresi (Cooldown, örn. 18–25 sn) ve/veya küçük bir `RunGold`/Enerji bedeli bulunur. Oyuncu bölüm başına en fazla 2–3 kartı aktif deste (Deck) olarak seçer.
* **Kod Entegrasyonu:** `AbilityCardDataSO` (`ScriptableObject`), `AbilityCardManager.cs` ve ekranın sağ/alt kenarında 2–3 yuvalı `AbilityBarUI`.
* **Hedef Faz:** **Aşama 3 (Taktik Derinlik — Kule Rolleri ile Birlikte).**

---

### 2.5. Belli Bir Seviyeden Sonra Seviyelere Özgü İmza Bot Dalgaları
* **Oyuna Uygunluk:** **Çok Yüksek.** İlk 10 bölüm temel kuralları öğretirken, **Seviye 10 sonrası** her bölümün kendine özgü bir "imza dalgası" olması oyunun tekrara düşmesini engeller.
* **Örnek İmza Dalgaları:**
  * *Seviye 11–20 (Kanyon):* **Çift Kanat Baskını** (yalnızca 1. ve 6. koridorlardan eşzamanlı hızlı koşucular).
  * *Seviye 21–30 (Mahzen):* **Kalkanlı Konvoy** (önde ağır zırhlı Stone Golem, arkasında yüksek hasarlı nişancılar).
  * *Seviye 31+:* **Bölünen Sürü** (ölünce 2 hızlı mini bota ayrılan düşmanlar) ve **Kule Donduran/Bozan Elit Botlar**.
* **Kod Entegrasyonu:** `GameplayData.cs` içine `WavePatternType` enum'u ve `CustomWaveDefinition` listesi eklenir. `GameManager.CreateEnemiesSequentiallyCoroutine` bu dalga desenini okuyarak koridor bazlı eşzamanlı spawn yapar.
* **Hedef Faz:** **Aşama 3 & Aşama 4 (Seviye 11–100 Açılımıyla Entegre).**

---

### 2.6. Rütbe Sistemi ve Rütbelere Özel Silahlar
* **Oyuna Uygunluk:** **Çok Yüksek (Uzun Vadeli Hedef & Prestij).**
* **Tasarım:**
  * Oyuncu her bölüm zaferinde, yıldız kazancında ve görev tamamladığında **Rütbe XP** kazanır.
  * **Örnek Rütbe Merdiveni (8 Kademe):** *Acemi Er → Onbaşı → Çavuş → Başçavuş → Teğmen → Yüzbaşı → Binbaşı → General*.
  * Her yeni rütbe: (1) Profil rozeti ve unvanı, (2) Kalıcı küçük pasif bonus (+%3 temel hasar / başlangıç kredisi), (3) **Rütbeye Özel Silah / Kule** kilidi açar (örn. Çavuş'ta *Buz Lazeri*, Teğmen'de *Çift Havan*, Binbaşı'da *Zincir Yıldırım*, General'de *Plazma Çekirdeği*).
* **Kod Entegrasyonu:** `RankDatabaseSO` (`ScriptableObject`), `RankManager.cs` ve `PlayerData` içine `RankId`, `RankXP`, `UnlockedRankWeaponIds` alanları eklenir. `TowerDataSO` üzerine `int RequiredRankLevel` alanı konur.
* **Hedef Faz:** **Aşama 4 (Meta İlerleme).**

---

### 2.7. Silah Atölyesi (Kendi Silahını İnşa Etme) ve Atölyedeki Silahla Oyuna Başlama
* **Oyuna Uygunluk:** **Çok Yüksek (Pazardaki En Güçlü Farklılaştırıcı).** Klasik merge oyunlarında herkes aynı sabit kulelerle başlar. Kendi silahını tasarlayıp savaşa onunla başlamak oyuncuda çok yüksek aidiyet yaratır.
* **Modüler Parça Yapısı (Basit, Anlaşılır ve Ölçeklenebilir):**
  * Oyuncu **3 ana yuvayı** birleştirerek kendi "İmza Silahını" kurar:
    1. **Gövde (Chassis):** Can, zırh ve kalkan kapasitesini belirler.
    2. **Namlu (Barrel):** Atış hızı, menzil ve namlu sayısını (tekli / çiftli / saçma) belirler.
    3. **Çekirdek / Mermi Tipi (Core):** Hasar tipini belirler (Standart, Buz/Yavaşlatma, Patlayıcı AoE, Zırh Delici Lazer).
  * **Oyuna Başlama Kuralı:** Oyuncunun Atölyede aktif ettiği ("Kuşan / Equip") özel silah, her bölüm başında doğrudan `MergeGrid` Slot 0'da (veya ilk `ActiveSlot`'ta) **Tier 1 / Özel İkonlu Komutan Silahı** olarak doğar ve bölüm içinde de güçlendirilebilir.
* **Kod Entegrasyonu:** `WeaponPartSO`, `CustomWeaponBlueprint` (PlayerData içinde serileşir), `WeaponWorkshopController.cs`. `GameManager.SpawnFromGameplayData` bölüm başında oyuncunun kuşandığı atölye silahını dinamik `TowerData` profiline dönüştürüp sahneye koyar.
* **Hedef Faz:** **Aşama 4 (Meta İlerleme — Rütbe Sistemi Sonrası).**

---

### 2.8. Silahlara Skin Getirilmesi (Kozmetik Özelleştirme)
* **Oyuna Uygunluk:** **Çok Yüksek (Pay-to-Win Olmayan Temiz Gelir Modeli).**
* **Tasarım:** Mevcut `TowerVisualController.cs` ve `TowerBeamEffect.cs` altyapısı, silah/kule görselini (`Sprite`), seçim çerçevesi rengini (`TowerSelectionEffect`) ve mermi/lazer rengini (`BulletStreamMaterial`) değiştirmeye son derece uygundur.
* **Gelir & Ödül Dengesi:** Skinler kesinlikle istatistik avantajı vermez (veya sadece görsel + özel patlama/lazer efekti sunar). Bazı skinler rütbe/başarım ödülü, özel temalı setler (Cyber, Altın, Buz, Lav) ise Elmas veya IAP ile satılır (`Docs/Yayin-Plani/Ticari.md` ile tam uyumlu).
* **Kod Entegrasyonu:** `TowerSkinDataSO` (`Sprite`, `BeamColor`, `BulletSprite`, `UnlockCostGems/IAPId`) + `TowerVisualController.ApplySkin(TowerSkinDataSO)`.
* **Hedef Faz:** **Aşama 4–5 (Meta & Monetization).**

---

### 2.9. Oto Yükseltme (Auto-Upgrade / Akıllı Yardımcı)
* **Oyuna Uygunluk:** **Yüksek (Konfor ve Gelir Özelliği).**
* **Tasarım:** Yoğun dalgalarda oyuncunun aynı anda hem kule taşıyıp hem merge yapıp hem de tek tek kule seçip `UpgradeBtn` basması yorucu olabilir.
* **Kurallar:**
  * İsteğe bağlı açılıp kapatılabilen bir **Oto-Yükseltme (Auto-Upgrade)** düğmesi eklenir.
  * Aktifken; `RunGold` eşiğe ulaştığında aktif savaş hattındaki en verimli (veya en düşük yükseltmeli) kuleyi otomatik yükseltir.
  * **Denge / Monetization:** Seviye 5'te ücretsiz kısa süreli deneme olarak tanıtılır; sonrasında ödüllü reklam (1 bölüm boyunca aktif) veya No-Ads/VIP paketiyle kalıcı açılabilir.
* **Kod Entegrasyonu:** `GameManager` veya `ActionAreaController` içinde periyodik (ör. her 0.5 sn) kontrol yapan hafif bir `AutoUpgradeController.cs`.
* **Hedef Faz:** **Aşama 4–5 (Meta & Monetization).**

---

### 2.10. Stratejik Karar: Sabit Silahlar vs. Asker / Ordu Sekmesi (Army Tab)
Önerdiğin alternatif fikir (*"Sabit silahların yerine asker ekleyip Atölye gibi Asker/Ordu sekmesi açma ve güç yükseltimini Ordu sekmesinden yapma"*) ürün kimliğini doğrudan belirleyen çok önemli bir eşiktir.

| Seçenek | Artıları | Riskleri / Maliyeti | Öneri |
| :--- | :--- | :--- | :--- |
| **A) Sadece Sabit Kule + Silah Atölyesi** | Mevcut 10 kule prefabı ve animasyonsuz kurulum hemen kullanılır; geliştirme hızlıdır. | Klasik TD hissiyatı taşır; karakter bağı daha düşüktür. | Hızlı MVP için uygun |
| **B) Tüm Kuleleri Askerle Değiştirme + Ordu Sekmesi** | Karikatür askerler (okçu, makineli tüfekçi, roketçi) mağaza reklamlarında (CTR) çok daha fazla dikkat çeker ve empati kurdurur. | Mevcut 10 kule prefabının ve görsellerinin sıfırdan asker sprite/animasyonlarıyla değişmesi gerekir (yüksek sanat maliyeti). | Yalnızca yeni sanat bütçesi varsa |
| **C) Hibrit Model — "Manga & Silah Atölyesi" (ÖNERİLEN)** | Kuleler yerine/yanına **asker operatörler** eklenir; **Silah Atölyesi** silahı üretir, **Ordu Sekmesi** askerin temel statlarını (can, atış hızı, kritik, zırh) kalıcı olarak yükseltir. Mevcut 10 silah/kule prefabı "ağır silah/taret" olarak korunur, üstüne/yanına kademeli asker birimleri açılır. | İki ekran (Atölye + Ordu) net ayrıştırılmalı ki UI karmaşıklaşmasın. | **En yüksek farklılaşma + sıfır çöp iş** |

**Öneri:** İlk sürümde (Aşama 1–3) mevcut 10 kule prefabıyla çekirdeği kilitle; Aşama 4'te **"Ordu & Atölye"** tek bir ana sekme altında iki alt sekme (`Silah Atölyesi` ve `Ordu / Birlikler`) olarak açılsın. Böylece mevcut emek boşa gitmez, asker konsepti kademeli olarak oyuna yerleşir.

---

## 3. Özelliklerin Birleşik Ana Plana Dağılım Özeti (Ne Zaman Eklenecek?)

[`YOL_HARITASI_VE_BUYUME_PLANI.md`](YOL_HARITASI_VE_BUYUME_PLANI.md) (8 Aralık 2026 birleşik sıralı plan) içinde bu özellikler aşağıdaki **kesintisiz adım numaralarıyla** yer alır:

| Sıra | Yeni Özellik | Birleşik Plandaki Yeri | Durum | Bağımlılık |
| :---: | :--- | :--- | :---: | :--- |
| **7** | Çift Katmanlı Yeni Para Sistemi (`RunGold` yenilgide sıfırlanır + Kalıcı `MetaGold`/`Gems`) | **Faz 1 — Adım 7** | **Tamamlandı** | `CurrencyManager` ve `EconomySettingsSO` (Adım 1) |
| **12** | Seviyeye Entegre Dinamik Slot Artma / Azalma | **Faz 2 — Adım 12** | Yapılacak | Tek slot doluluk kuralı (Adım 4) ve ilk açılış/öğretici (Adım 9–10) |
| **15** | Özel Yetenek Kartları (Ateş Topu, Havan, Ok Yağmuru, Buz Şoku) + Barikat | **Faz 3 — Adım 15** | Yapılacak | Kule rolleri ve `ApplySlow` / AoE hasar altyapısı (Adım 14) |
| **17** | Ücretli Bot Gönderme (Seviye Geçişine Entegre) + Slot Odaklama | **Faz 3 — Adım 17** | Yapılacak | `RunGold` (Adım 7) + Dinamik Slotlar (Adım 12) |
| **18** | Seviye 10+ İmza Bot Dalgaları (Özel Dalga Desenleri) | **Faz 3 — Adım 18** | Yapılacak | Boss mekanikleri (Adım 16) ve ilk 10 bölüm dengesi |
| **21** | Rütbe Sistemi ve Rütbelere Özel Silahlar | **Faz 4 — Adım 21** | Yapılacak | `PlayerData` kalıcı kayıt/geri yükleme (Adım 5) & arşiv/meta (Adım 19) |
| **22** | Silah Atölyesi (Kendi Silahını İnşa Etme) + Atölye Silahıyla Oyuna Başlama | **Faz 4 — Adım 22** | Yapılacak | Rütbe Sistemi (Adım 21) + Kalıcı Meta Ekonomi (Adım 7) |
| **23** | Ordu Sekmesi (Asker Birimleri & Kalıcı Güç Yükseltmesi — Hibrit) | **Faz 4 — Adım 23** | Yapılacak | Atölye & Kalıcı Geliştirme Ekranı (Adım 19 & 22) |
| **24** | Silahlara Skin Sistemi (Kozmetik Görsel + Mermi/Işın Teması) | **Faz 5 — Adım 24** | Yapılacak | `TowerVisualController` + Mağaza/Kozmetik altyapısı (Adım 19) |
| **27** | Oto Yükseltme (Auto-Upgrade Yardımcısı) | **Faz 5 — Adım 27** | Yapılacak | Ödüllü Reklam / No-Ads paketi (Adım 25–26) |

---

## 4. Oyuncu Tutma (Retention) ve Gelir (Monetization) Etkisi

1. **D1 Retention (İlk Gün):** Dinamik slotlarla sade başlayan Seviye 1–2 + yenilgide sıfırlanan ama hızlı akan `RunGold` + ilk özel kart (Ateş Topu) oyuncuyu ilk 3 dakikada bağlar.
2. **D7–D30 Retention (Orta/Uzun Vade):** Rütbe atlayıp yeni özel silah açmak, kendi silahını Atölyede inşa edip savaşa onunla başlamak ve Seviye 10+ imza dalgalarına karşı deste/ordu kurmak sürekli yeni hedef üretir.
3. **Sürdürülebilir Gelir:** Silah Skinleri (kozmetik IAP), Oto-Yükseltme (ödüllü reklam / VIP), Bölüm Sonu 2x Meta Ödülü ve Atölye Parça Sandıkları sayesinde oyunu Pay-to-Win yapmadan yüksek ARPU elde edilir.
