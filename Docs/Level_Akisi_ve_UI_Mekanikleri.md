# Level Akışı, Kaybetme/Kazanma Kuralları ve UI Tasarım Dokümanı

Bu doküman; **Merge Shooter Cartoon** projesinde oluşturulan seviye içi kaybetme mekanikleri, dinamik süre dengelemesi, düşman ilerleme barı, başarı yüzdesi / yıldız hesaplama formülleri ve Unity Editor'de oluşturulan popupları açıklamaktadır.

---

## 1. Temel Oyun Kuralları & Matematiksel Modeller

### 1.1. Kaybetme Kuralları (Defeat Conditions)
Oyuncu iki farklı durumda oyunu kaybeder:
1. **Savunma Hattının Çökmesi (`AllLanesLost`):**
   - Düşman koridorun sonuna ulaştığında ve o hatta kule yoksa aktif savaş slotu (`ActiveSlot`) imha edilir.
   - Sahnedeki **6 aktif koridorun tamamı** kaybedildiğinde yenilgi (`TriggerDefeat(DefeatReason.AllLanesLost)`) tetiklenir.
2. **Süre Aşımı (`TimeOut`):**
   - Her seviyenin başında oyuncuya verilen geri sayım süresi sıfıra ulaştığında (`RemainingCombatTime <= 0`), eğer savaş alanında halen canlı veya doğacak düşman varsa oyuncu zaman aşımından kaybeder (`TriggerDefeat(DefeatReason.TimeOut)`).

---

### 1.2. Seviye Başarı Oranı & Yıldız Derecelendirmesi (Performance & Star Rating)
Bölüm tamamlandığında oyuncunun performansı **%0 - %100** skalasında hesaplanır:

$$\text{Başarı Puanı} = \text{Koridor Puanı (50)} + \text{Süre Puanı (30)} + \text{Düşman Puanı (20)}$$

* **Koridor Sağlamlık Puanı (%50):**  
  $$\text{Koridor Puanı} = \left(\frac{\text{Sağlam Koridor Sayısı}}{\text{Toplam Koridor (6)}}\right) \times 50$$
* **Süre Verimlilik Puanı (%30):**  
  $$\text{Süre Puanı} = \left(\frac{\text{Kalan Süre}}{\text{Toplam Süre}}\right) \times 30$$
* **Hedef Tamamlama Puanı (%20):**  
  $$\text{Düşman Puanı} = \left(\frac{\text{Öldürülen Düşman}}{\text{Hedef Düşman}}\right) \times 20$$

#### Yıldız Eşikleri ve Rütbeler:
| Yıldız | Koşul | Unvan / Rütbe | Bonus Ödül |
| :---: | :--- | :--- | :--- |
| ⭐⭐⭐ | 0 Koridor Kaybı (6/6 Sağlam) ve $\ge$ %78 Puan | **KUSURSUZ KOMUTAN!** | Maksimum Altın + Garanti Elmas (Gem) |
| ⭐⭐ | En az 4 Koridor Sağlam ve $\ge$ %55 Puan | **ÇELİK SAVUNMA!** | Yüksek Altın + %15 Elmas Şansı |
| ⭐ | En az 1 Koridor Sağlam (< %55 Puan) | **KIL PAYI ZAFER!** | Temel Altın + Süre Bonusu |

---

### 1.3. Seviye Süre Dengelemesi (Level Time Balancing)
Her seviyenin zorluğu, düşman sayısı ve temposuna göre `GameplayData` içerisinde süreler gerçekçi biçimde ayarlandı:

| Seviye | Düşman Sayısı | Dalga Sayısı | Süre Sınırı | Dalga Türü / Taktiksel Amaç |
| :---: | :---: | :---: | :---: | :--- |
| **Level 01** | 14 | **4 Dalga** | **45 Saniye** | Temel mekanikleri ve merge yapmayı kavrama, rahat süre. |
| **Level 02** | 16 | **4 Dalga** | **50 Saniye** | İlk hızlı minyonlar, aktif slotlara erken kule yerleştirme baskısı. |
| **Level 03** | 18 | **4 Dalga** | **55 Saniye** | Çoklu koridor dağılımı, hatlar arası kule taşıma gereksinimi. |
| **Level 04** | 20 | **5 Dalga** | **60 Saniye** | Yüksek can havuzu; Tier 2 kule ihtiyacı. |
| **Level 05** | 24 | **5 Dalga** | **75 Saniye** | **Troll Mini-Boss Dalgası!** Yüksek tansiyon, odaklanmış ateş gereksinimi. |
| **Level 06** | 24 | **5 Dalga** | **65 Saniye** | Hızlı seri minyonlar, kısa süreli refleks dalgası. |
| **Level 07** | 26 | **5 Dalga** | **70 Saniye** | Zırhlı düşmanlar, saniye başına hasar (DPS) kontrolü. |
| **Level 08** | 28 | **6 Dalga** | **75 Saniye** | Swarm (sürü) dalgası, birden fazla koridorda eşzamanlı tehdit. |
| **Level 09** | 30 | **6 Dalga** | **80 Saniye** | Yoğun düşman akını; Tier 3+ kule kombinasyonları. |
| **Level 10** | 34 | **6 Dalga** | **95 Saniye** | **Dragon Overlord Boss Savaşı!** Zamanla yarışılan destansı zirve savaşı. |

---

## 2. Unity Editöründe Oluşturulan UI Hiyerarşisi

> [!IMPORTANT]
> Proje kuralına tam uyularak hiçbir UI objesi runtime sırasında kodla üretilmemiştir (`new GameObject` kullanılmamıştır). Tüm öğeler Unity Editöründe kalıcı olarak sahneye yerleştirilmiş ve `SetupLevelFlowUIEditor.cs` aracıyla serialize edilmiştir.

### 2.1. TopBar Panelleri
1. **`WaveProgressPanel` (Orta Üst):**
   * `WaveTitleText`: Bölüm adını gösterir ("SEVİYE 1" veya kırmızı renkte "BOSS DALGASI!").
   * `EnemyCountText`: Düşman hedefini gösterir ("DÜŞMAN: 2 / 4").
   * `FillBar`: Düşmanlar öldürüldükçe yeşilden dolan akıcı görsel çubuk.
   * `WaveProgressUIController` bileşeni tarafından yönetilir.
2. **`TimerPanel` (Sağ Üst):**
   * `TimerText`: Geri sayım süresini gösterir (`00:45`, `00:10`).
   * Normalde beyaz, 20 saniye altında turuncu, son 10 saniyede kırmızıya döner.
   * `LevelTimerController` bileşeni tarafından yönetilir.

### 2.2. Popups Grubu (`GameplayCanvas/Popups`)
1. **`DefeatPopup` (Yenilgi Ekranı):**
   * `DarkOverlay`: Ekranı karartan yarı şeffaf katman.
   * `CardBox`: Cartoon kutusu (650x750 px).
   * `TitleText`: "SAVUNMA ÇÖKTÜ!" veya "ZAMAN TÜKENDİ!".
   * `ReasonText`: "Tüm aktif koridorlar yok edildi!" / "Süre doldu!".
   * `StatsText`: Öldürülen düşman sayısı ve hayatta kalınan süre.
   * `RetryButton`: Bölümü anında baştan başlatan buton.
   * `HomeButton`: Ana menüye dönüş butonu.
2. **`VictoryPopup` (Zafer & Başarı Ekranı):**
   * `DarkOverlay`: Arka plan karartması.
   * `CardBox`: Geniş zafer kutusu (680x850 px).
   * `TitleText`: "SEVİYE 1 TEMİZLENDİ!".
   * `RankTitleText`: "KUSURSUZ KOMUTAN!" (Cyan/Gold).
   * `StarsContainer`: 3 adet altın yıldız slotu (`Star_1`, `Star_2`, `Star_3`).
   * `PerformanceText`: "Başarı Oranı: %95".
   * `LanesInfoText` & `TimeInfoText`: Koridor ve kalan süre bonus detayları.
   * `RewardSummaryText`: "+280 Altın, +1 Elmas".
   * `NextLevelButton`: Sonraki seviyeyi başlatan buton.
   * `RetryButton`: Skoru artırmak için seviyeyi tekrar deneme butonu.

---

## 3. İnisiyatif Alınarak Eklenen Özellikler Listesi (Adım Adım)

Kullanıcı talebi doğrultusunda oyunu daha eğlenceli, gerilimli ve sürükleyici kılması için eklenen inisiyatifler:

1. **Son 10 Saniye "Clutch / Adrenalin" Gerilim Modu:**
   * Süre 10 saniyenin altına düştüğünde sayaç kırmızı renge bürünür ve kalp atışı ritminde nabız (`Sin` dalgalı scale pulse) atarak oyuncuya zaman baskısını hissettirir.
2. **Zafer Yıldızlarının Sıralı Patlama Animasyonu:**
   * Zafer kutusu açıldığında 3 yıldız tek seferde değil; aralarında 0.15 saniye gecikmeyle yaylanarak (overshoot pop-in) teker teker parlayarak açılır. Bu his mobil oyunlardaki tatmin duygusunu (dopamin) katlar.
3. **Başarı Rütbeleri (Komutan Unvanları):**
   * Sadece kuru bir yüzde göstermek yerine oyuncuya performansa göre unvan verilir:
     * %80+: *"KUSURSUZ KOMUTAN!"*
     * %55 - %79: *"ÇELİK SAVUNMA!"*
     * %54 altı: *"KIL PAYI ZAFER!"*
4. **Çoklu Koridor Bonus Çarpanı:**
   * Sağlam kalan her bir koridor için kasaya ekstra altın eklenir (`res.IntactLanes * (8 + level * 2)`), böylece oyuncu koridorlarını korumak için daha çok çaba harcar.
5. **Kalan Süre Altın Dönüşümü:**
   * Zaman sınırından erken bitiren oyuncunun kalan her saniyesi altına dönüştürülür (`Kalan Saniye * 2.5`), bu da agresif ve hızlı kule kurulumunu ödüllendirir.
6. **Boss Seviyelerine Özel Görsel Tema:**
   * 5 ve 10 gibi Mini-Boss / Boss seviyelerinde TopBar ilerleme çubuğu ve başlığı otomatik olarak kan kırmızısı *"BOSS DALGASI!"* moduna geçer.

---

## 4. Seviye Başlangıcı & Süre Sayacı Senkronizasyonu (Geri Bildirim Düzeltmesi)

* **Yaşanan Durum:** Seviye açıldığında `GameManager` üzerinde 5 saniyelik bir `preparationDuration` (Hazırlık Evresi) tanımlıydı. Bu 5 saniye boyunca savaş henüz başlamadığı için süre sayacı editör varsayılanı olan `01:00` değerinde sabit kalıyor, 5 saniye dolup düşmanlar kulelerin menziline girdiğinde ise sayaç birden çalışmaya başlıyordu. Bu da oyuncuda *"Sayaç sadece kule düşmanla etkileşime girdiğinde çalışıyor"* algısı yaratıyordu.
* **Yapılan Düzeltmeler:**
  1. `GameManager.preparationDuration` varsayılan değeri `0f` olarak ayarlandı ve sahnedeki `GameManager` bileşeni güncellendi. Artık bölüm yüklenir yüklenmez hazırlık gecikmesi olmadan savaş evresi doğrudan başlar.
  2. `SpawnFromGameplayData()` metodunda, seviye yüklenir yüklenmez (frame 0) `LevelTimerController` ve `WaveProgressUIController` anında seviyenin gerçek `TimeLimit` (Örn: `00:45`) ve `EnemyCount` değerleriyle initialize edilir; sahnede hiçbir zaman bayat/statik `01:00` yazısı kalmaz.
  3. `CombatTimerCoroutine` 0.2 saniyelik kesikli bekleme yerine `Time.deltaTime` ile frame bazlı akıcı hale getirildi ve gereksiz GC string tahsisleri engellendi. Dolgu barı ve sayaç seviye başlar başlamaz akıcı ve kesintisiz şekilde geriye sayar.

---

## 5. Popupların Açılması ve Periyodik Dalga Sistemi (Son Düzeltmeler)

### 5.1. Victory ve Defeat Popuplarının Açılmama Sorununun Çözümü
* **Sorunun Kaynağı:** Sahnede `DefeatPopup` ve `VictoryPopup` GameObjects hiyerarşide inaktif (`m_IsActive: 0`) olarak kaydedilmişti. Unity yaşam döngüsünde inaktif nesneler üzerindeki `Awake()` çağrılmadığından `DefeatPopupController.Instance` ve `VictoryPopupController.Instance` referansları `null` kalıyordu. Bu nedenle `GameManager` zafer veya yenilgi anında popuplara erişemiyor ve oyun donuk kalıyordu.
* **Geliştirilen Çözüm:**
  1. **Çift Emniyetli Singleton:** `DefeatPopupController.Instance` ve `VictoryPopupController.Instance` property'lerine `FindAnyObjectByType<...>(FindObjectsInactive.Include)` eklendi. Nesne inaktif olsa dahi çalışma anında hafızadan bulunur ve `gameObject.SetActive(true)` ile anında sahneye getirilir.
  2. **Doğrudan Seri Bağlantı:** `GameManager` üzerine `defeatPopup` ve `victoryPopup` serialized referansları eklendi ve sahnede doğrudan bağlandı.
  3. **Sahne Durumu:** Sahnedeki `DefeatPopup` ve `VictoryPopup` nesneleri aktif edildi; kendi `Awake()` fonksiyonları görsel içeriklerini (`popupRoot`) başlangıçta güvenle gizleyecek şekilde ayarlandı.
  4. **Güvenli Buton Listener'ları (`EnsureListeners`):** Tekrar Dene ve Sonraki Seviye butonlarının listener'ları her popup açılışında doğrulanarak butonların her zaman tepki vermesi garanti altına alındı.

### 5.2. Seviye Süresi Boyunca Periyodik Düşman Dalgaları (Wave System)
* **Önceki Durum:** Level 1'de yalnızca 4 düşman bulunuyor ve 8 saniye içinde tüm düşmanlar ölünce geriye kalan 37 saniye boyunca hiçbir düşman gelmiyor, oyun duruyordu.
* **Geliştirilen Dinamik Dalga Sistemi:**
  1. **Dalga Gruplaması:** Seviyelerdeki düşmanlar tek bir düz liste yerine dalgalara bölündü (`TotalWavesCount`, örn. Level 1 için 4 dalga).
  2. **TopBar Dalga Bilgisi:** `WaveProgressUIController` içine `SetWaveInfo` eklenerek üst barda `SEVİYE 1 - DALGA 1/4`, `DALGA 2/4` ve son dalgada `SON DALGA!` ibareleri canlı olarak gösterilmeye başlandı.
  3. **Erken Temizleme Ödülü (`EarlyClearGracePeriod`):** Oyuncunun kuleleri o dalgadaki düşmanları hızlıca yok ederse, oyuncu dakikalarca beklemez; 2.5 saniyelik taktiksel nefes alma ve kule birleştirme (merge) süresinin ardından bir sonraki dalga hemen hücuma kalkar.
  4. **Zaman Aşımı Baskısı (`WaveInterval`):** Düşmanlar öldürülemezse dahi 8 saniye sonra yeni dalga gelerek koridorlara baskı kurar ve seviye süresinin gerilimini canlı tutar.
  5. **Seviye Dengesi:** Level 1'den Level 10'a kadar düşman sayıları ve dalgalar sürelere göre optimize edildi (Level 1: 14 düşman, Level 2: 16 düşman ... Level 10: 34 düşman + Overlord Boss).
  6. **Sonuç Akışı:**
     * Son dalga dahil tüm düşmanlar öldürüldüğünde $\rightarrow$ **Level Completed (`VictoryPopup`) açılır**, kalan süre altına dönüşür.
     * 6 koridorun tamamı çökerse veya süre dolarsa $\rightarrow$ **Level Failed (`DefeatPopup`) açılır**, neden ve istatistiklerle birlikte "Tekrar Dene" butonu sunulur.


---

## 6. Aktif Slotların (ActiveSlot) Konum Güvencesi ve Üst Bar İyileştirmeleri

### 6.1. Aktif Slotların Runtime Kayma Sorununun Çözümü
* **Sorunun Belirtisi:** Oyun çalıştırıldığında (Runtime / Play Mode), `ActiveTowersBG` altındaki 6 yeşil aktif savaş slotu (`ActiveSlot_0` .. `ActiveSlot_5`) yukarı ve sağa doğru kayarak koridorların ve kulelerin üzerinde havada duruyordu.
* **Kök Neden:** `GameManager.cs` içerisindeki `LockLanesLayout()` metodu, çalışma zamanında her bir slotun `anchoredPosition` ve `sizeDelta` değerlerini el yordamıyla eziyor ve ardından `ActiveTowersBG` üzerindeki `HorizontalLayoutGroup` bileşenini kapatıyordu (`hlg.enabled = false;`). Slotların anchor'ları `(0, 0)` olduğu için layout kapatıldığında sol alt köşeye göre serbest kalan koordinatlar slotları sağa ve yukarı fırlatıyordu.
* **Geliştirilen Çözüm:**
  1. `LockLanesLayout()` metodundaki koordinat ezme ve `HorizontalLayoutGroup`'u kapatma mantığı kaldırıldı.
  2. `StartCoroutine(LockLanesLayoutCoroutine());` çağrısı `Start()` içinden kaldırıldı.
  3. `HorizontalLayoutGroup`'un açık kalması sağlandı.
  4. Koridor imha edildiğinde (`DestroyActiveSlot(laneIndex)`), slot GameObject'i kapatılmayıp yalnızca `Image` ve `Collider2D` bileşenleri pasif yapıldığı için (`slotImage.enabled = false`), `HorizontalLayoutGroup` diğer slotları ASLA kaydırmaz, daraltmaz veya yeniden konumlandırmaz.
  5. Unity Editörde tanımlanan hiyerarşi, hizalama ve spacing değerleri çalışma anında %100 korunur.

### 6.2. Üst Bar Metin Çakışması Düzeltmesi
* **Sorun:** Seviye ve dalga bilgisi ("SEVİYE 1 - DALGA 1/4") ile düşman sayacı ("DÜŞMAN: 0 / 14") üst barda birbirinin üstüne biniyordu.
* **Çözüm:** `WaveTitleText` (sol yarı, `anchorMax: 0.50`, sol hizalı, oto-küçülme 8-12pt) ve `EnemyCountText` (sağ yarı, `anchorMin: 0.52`, sağ hizalı, oto-küçülme 8-12pt) birbirini kesmeyecek şekilde ayrıştırıldı.


### 6.3. İlk Düşman Yolunda Düşman Doğmama ve Slot Kaybı Sorununun Kök Nedeni & Çözümü
* **Sorunun Belirtisi:** Seviye başladığında ilk koridorda (`EnemyRoads_0` / Lane 0) hiçbir düşman oluşmuyor ve slotların tamamı sağa kaymış gibi görünüyordu (Lane 0'da aktif yeşil slot kutusu görünmüyordu).
* **Kök Neden:**
  1. Oyun başladığı ilk frame'de (Frame 0), Canvas ve UI Layout hesaplamaları henüz tamamlanmadığı için `EnemyRoads_0`'ın `rect.height` değeri 0 (`yMax = 0`, `yMin = 0`) dönüyordu.
  2. Bu nedenle ilk düşman yolun en tepesi yerine `(0, 0)` koordinatına yerleşiyordu.
  3. Frame 1'de `EnemyMovementController.Update` metodu `0 <= (0 + stoppingDistance)` koşulunu sağlayarak düşmanın daha doğar doğmaz yolun sonuna ulaştığını varsayıp `StopMoving()` çağırıyordu (`IsMoving = false`).
  4. `EnemyCombatController.Update` içerisinde ise yolun sonu kontrolü hatalı biçimde `!enemy.MovementController.IsMoving` olarak yazılmıştı. Bu nedenle hareket etmeyen veya doğan düşman anında "yolun sonuna geldi" sayılarak `HandleLaneDefenseEngagement()` çağrılıyor ve o hatta henüz kule yerleştirilmediği için `ActiveSlot_0` **Frame 1'de anında imha ediliyordu** (`_destroyedActiveSlotIndices.Add(0)` ve `slotImage.enabled = false`).
  5. Slot 0 kapandığı için oyuncu sol başta yeşil kutuyu göremiyor ve diğer slotları sağa kaymış algılıyordu.
  6. Üstelik `GameManager.CreateEnemyAtLane` koridor seçerken `IsActiveSlotDestroyed(validLane)` kontrolü yaptığı ve Slot 0 ilk frame'de imha edilmiş olduğu için koridor 0'ı "yıkılmış" sayıp tüm düşmanları Koridor 1'e ve diğer koridorlara yönlendiriyordu. Sonuç olarak ilk koridorda hiçbir zaman düşman doğmuyordu.
* **Uygulanan Çözüm:**
  1. `EnemyMovementController` bileşenine `HasReachedEndOfRoad` (Yolun Sonuna Ulaştı mı?) durumu eklendi. Düşman sadece yol yüksekliği geçerliyken (`roadHeight > 50f`) ve fiziksel olarak yolun dibine (`bottomLimit`) indiğinde bu bayrak aktifleşir.
  2. `EnemyCombatController` içindeki `isAtEndOfRoad` kontrolü `!IsMoving` yerine doğrudan `HasReachedEndOfRoad` ve düşmanın yolun alt sınırında (`anchoredPosition.y <= yMin + 150f`) olup olmadığı kontrollerine bağlandı.
  3. `GameManager.CreateEnemiesSequentiallyCoroutine` başında `yield return null;` ile 1 frame beklenerek Canvas ve HorizontalLayoutGroup motorunun tüm yol ve slot ölçülerini kesinleştirmesi sağlandı.
  4. Düşman spawn pozisyonunda yol boyutu 0 ise Canvas yüksekliğine uygun güvenli üst nokta fallback'i (`450f`) eklendi.
  5. Artık Seviye 1 başladığında `ActiveSlot_0` açık kalır, ilk düşman tam olarak Koridor 0'ın en tepesinden doğarak aşağı doğru yürür.
