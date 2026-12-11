# Merge Shooter Cartoon — Birleşik Ana Yol Haritası, Durum ve Yürütme Planı

**Son Düzenleme / Birleştirme Tarihi:** 11 Aralık 2026
**Amaç:** Projede dağınık halde bulunan tüm teknik denetim, tasarım, özellik genişleme, seviye, barikat, QA ve yayın planlarını **tek bir tutarlı, eksiksiz ve kesintisiz sıralı ana planda** birleştirmek; bugüne kadar **yapılanları** ve **yapılmayanları** kod kanıtlarıyla netleştirmek ve **sıradaki aşamaları** bağımlılık sırasına göre (`Adım 9 → Adım 32`) düzenlemek.

> **TEK YETKİLİ YÜRÜTME KAYNAĞI VE AKTİF DURUM**
> * **Şu Anki Sıradaki Aşama / İşlem:** **Faz 2 — Adım 11** (`Görsel/İşitsel Tatmin (Game Feel, SFX/VFX, Vuruş FloatingText), Ayarlar ve Prefab Eşitleme (B08, İ08)`)
> * **Önerilen Model:** `Gemini 4 Hydrogen (Medium)`
> * **Tamamlanan Son Adım:** **Faz 2 — Adım 10A** (`Tutorial Asset Görsel Entegrasyonu — 11 Aralık 2026`, Unity EditMode **71/71** test geçti)
> * **Kesin Yürütme Sırası:** `11 → 12 → 13 → 14 → 15 → 16 → 17 → 18 → 19 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 27 → 28 → 29 → 30 → 31 → 32`
> * **Yapay Zekâ Talimatı:** Kullanıcı *"sıradaki aşama nedir?"* dediğinde bu kutudaki (ve Bölüm 3'teki `[ ]` işaretli ilk) adımı, fazını ve önerilen modelini söyle. Kullanıcı *"yap"* dediğinde o adımı uygula, derle ve test et; tamamlanınca bu dosyada ilgili adımı `[x]` yap, bu kutuyu bir sonraki `[ ]` adıma ilerlet ve [`PROJE_DURUM_VE_GELISTIRME_RAPORU.md`](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) ile [`GELISTIRMELER.md`](GELISTIRMELER.md) kayıtlarını senkronize et.

---

## 1. Projedeki Tüm Planların Birleşik Haritası (Kaynak Eşleştirmesi)

Bu ana plan aşağıdaki tüm belgelerin kapsamını **kayıpsız biçimde** tek sırada toplar. Ayrıntılı şartname, tablo ve matematiksel formüller ilgili kaynak dosyalarda korunmuştur:

| Kaynak Plan / Doküman | Kapsamı | Bu Ana Plandaki Karşılığı | Güncel Durum |
| :--- | :--- | :--- | :--- |
| [`Docs/Tutorial_Asset_Analizi_ve_Entegrasyon_Plani.md`](Docs/Tutorial_Asset_Analizi_ve_Entegrasyon_Plani.md) | Tutorial paketi envanteri, seçili PNG sunumu, prefab/presenter, etkileşim ve QA şartnamesi | **Adım 10A** (Adım 10 alt işi) | **Analiz/plan hazır; uygulama ve Unity doğrulaması bekliyor** |
| [`PROJE_DURUM_VE_GELISTIRME_RAPORU.md`](PROJE_DURUM_VE_GELISTIRME_RAPORU.md) | `B01–B16` teknik bulgular, `İ00–İ10` iş paketleri | **Adım 1–6** (çekirdek), **Adım 11** (`B08` prefab YAML eşitlemesi), **Adım 28–32** | `B01–B16` kodu büyük ölçüde tamamlandı; `İ07–İ10` açık |
| [`Docs/Level_Akisi_ve_UI_Mekanikleri.md`](Docs/Level_Akisi_ve_UI_Mekanikleri.md) & [`Docs/UI_Design_Principles.md`](Docs/UI_Design_Principles.md) | Kazanma/kaybetme, yıldız formülü, dalga sistemi, popuplar, TopBar, normalize UI anchorları | **Adım 1 & Adım 8** | **Tamamlandı** |
| [`Docs/Merge_Shooter_Oyun_Tasarimi.md`](Docs/Merge_Shooter_Oyun_Tasarimi.md) | `K01–K03` karma akış, `İ01–İ03` koridor kaybı/drag-ateş/sonuç entegrasyonu | **Adım 1** (çekirdek), **Adım 9** (isteğe bağlı hazırlık/erken başlatma kararı) | Çekirdek **Tamamlandı**; hazırlık UX kararı **Adım 9** |
| [`YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md`](YENI_OZELLIKLER_TASARIM_VE_ENTEGRASYON_PLANI.md) | Çift katmanlı ekonomi, dinamik slotlar, yetenek kartları, ücretli bot/odak slot, imza dalgalar, rütbe, atölye, hibrit ordu, skin, oto-yükseltme | **Adım 7** (`RunGold/MetaGold`), **Adım 12, 15, 17, 18, 21, 22, 23, 24, 27** | **Adım 7 Tamamlandı**; **Adım 12–27 Yapılacak** |
| [`Docs/Merge_Shooter_Barikat_Plani.md`](Docs/Merge_Shooter_Barikat_Plani.md) | `B01–B06` koridor donduran Barikat mekaniği & `T01–T13` kabul testleri | **Adım 15** (Taktik savunma yetenekleriyle birleşik ilk modül) | **Yapılmadı** |
| [`Docs/Yayin-Plani/README.md`](Docs/Yayin-Plani/README.md) (`Icerik`, `Ekonomi`, `Isler`, `Test`, `Ticari`) | `L01–L10` dengesi, `C03/C05/C10` sabit meydan okumalar, ateş disiplini, ikmal/enkaz, Karakol Atölyesi, 16 QA/Yayın kapısı | **Adım 14, 16, 17, 18, 19, 24, 26, 29–32** | **Yapılmadı** |
| [`Docs/GameDiscovery-2026-11-05/08_DEVELOPMENT_ROADMAP.md`](Docs/GameDiscovery-2026-11-05/08_DEVELOPMENT_ROADMAP.md) | `NEW-FEATURE-001..012` (tehdit istihbaratı, ateş modu, kalkan eskortu, doktrin, enkaz rölesi, boss patterni, arşiv/ustalık, sefer, kondansatör) | **Adım 1, 3, 7** (çekirdek), **Adım 10, 13, 14, 16, 17, 19, 32** | Çekirdek (`001, 003, 004` tabanı) **Tamamlandı**; diğerleri **Yapılacak** |
| [`LEVELS_100_DESIGN_PLAN.md`](LEVELS_100_DESIGN_PLAN.md) & [`LEVELS_100_MASTER_DATA.json`](LEVELS_100_MASTER_DATA.json) | 10 dünya / 100 bölüm master verisi | Seviye 1–10 `.asset` hazır; Seviye 11–100 **Adım 20** | **1–10 Hazır, 11–100 Bekliyor** |

---

## 2. Bugüne Kadar Yapılanlar (Faz 0 & Faz 1 — Tamamlananlar ve Kısmi Durumlar)

> **Doğrulama Notu:** Aşağıdaki maddeler kaynak kod, sahne, ScriptableObject varlıkları ve commit geçmişi incelenerek doğrulanmıştır. `MergeShooterAcceptanceTests.cs` içinde **54**, `SaveSystemResilienceTests.cs` içinde **13** test metodu bulunmaktadır (`AcceptanceTestResults.txt` 52/52; Milestone 1.6 batchmode kaydı 59/59 geçer sonuç raporlamıştır).

### FAZ 0 & FAZ 1 — Çekirdek Oynanış, Teknik Güvenilirlik ve Ekonomi Temeli (`Tamamlandı`)

- [x] **Adım 1. Çekirdek Oynanış, Dalga, Popuplar, Mermi Fiziği, Müzik ve Kabul Testleri (`İ00`, `B07, B09, B10, B11`, `K01–K03`)**
  * **Yapılanlar:**
    * 12 slotlu `MergeGrid` + 6 koridorlu `ActiveTowersBG` (`HorizontalLayoutGroup` + `LateUpdate` dünya X kilidi + koridor imhasında şeffaf `Image` ile kaymasız düzen).
    * `Tower` + 4 modüler kontrolcü (`TowerHealthController`, `TowerCombatController`, `TowerMovementController`, `TowerUpgradeController`) ve `TowerBeamEffect`.
    * `Projectile.cs` havuzlama (object pooling), `knockback`, `stun`, `slow`, `areaRadius`, `pierceCount` ve UI koridor çarpışma mantığı; `EnemyMovementController` + `EnemyCombatController` + `EnemyVisualController` can barı/ölüm/Lane-0 koruması.
    * `GameManager` dalga sistemi (`WaveCount`, `EarlyClearGracePeriod`, `WaveInterval`), `LevelTimerController`, `WaveProgressUIController`, `VictoryPopupController` (3 yıldız formülü), `DefeatPopupController` (`AllLanesLost`, `TimeOut`, `EnemyTargetNotReached`).
    * `ActionAreaController` (Shop/Buy/Upgrade/Trash butonları, teklif havuzu `RollNextBuyOffer`, geri dönüşüm) ve `AudioManager` (`BGM_Gameplay.wav`, `PlayerPrefs` ses ayarı).
    * İlk 10 seviye (`GameplayData_Level01..10.asset`), 10 kule (`TowerData_01..10`, `Tower1..10_Prefab`) ve 10 düşman (`EnemyData_01..10`, `Monster01..10`) varlıkları.
  * **Kısmi Kalan Nokta (Açık):** `B08` için `TowerCombatController.Awake` runtime'da `onlyFireInActiveSlot = true` zorunlu kılsa da `Tower1..10_Prefab.prefab` YAML değerlerinde `onlyFireInActiveSlot: 0` görünmektedir (Adım 11'de prefab YAML senkronu kapatılacaktır).

- [x] **Adım 2. Kayıt Dayanıklılığı, Hesap Ayrımı, Bulut/Yerel Çakışma ve Şifreleme (`İ01`, `B01–B04, B15`)**
  * **Yapılanlar:**
    * `DefaultSaveSystem.LoadAsync` yerel `Exists` kısa devresi kaldırıldı (`B01`).
    * `SaveKeyHelper` (`PlayerData_{uid}.save`), `ISaveMetadata` (`OwnerPlayerId`, `Revision`, `LastModifiedUtc`, `LastSyncedUtc`, `PendingCloudSync`), `SaveConflictResolver` ve `CloudSyncStorage.FlushPendingUploadsAsync` retry kuyruğu eklendi (`B02`).
    * `SaveManager.SaveGameAsync` eşzamanlı kayıt kilidi, `WorldTimeApiProvider` 3 sn zaman aşımı/UTC parse ve `OnApplicationQuit` anında senkron yerel kayıt eklendi (`B03`).
    * `DiskSaveStorage` benzersiz `.tmp` + `Flush(true)` + atomik `File.Replace`, bozuk veriyi `quarantine/` klasörüne taşıyıp `.bak` yedeğinden kurtarma eklendi (`B04`).
    * `AesEncryptor` V2 rastgele 16-byte IV + AES-256-CBC + HMAC-SHA256 (V1 geriye dönük uyumlu) güncellendi (`B15`).

- [x] **Adım 3. Güvenli Birleştirme (Merge) Korumaları (`İ04`, `B05`, `NEW-FEATURE-003` çekirdek)**
  * **Yapılanlar:** `GameManager.CanMergeTowers` / `TryValidateMerge` (`MaxMergeTier = 10`, tier eşitliği, canlılık ve Tier 1 fallback'siz sıkı asset çözümleme), `MergeTowers` önce yeni kuleyi doğrulayıp sonra eskileri silen rollback koruması, `TowerMovementController.CanMergeWith` merkezileştirmesi ve başarısız merge'de `SnapBackToOriginalSlot` eklendi.

- [x] **Adım 4. Savaş Koordinatı, Tek Slot Doluluk Kuralı ve Factory Temizliği (`İ02, İ03`, `B06, B12, B13`)**
  * **Yapılanlar:** `CombatCoordinateSpace` (`GetDistanceInCanvasUnits`, `GetRoadHeightScale` ile 9:16, 9:19.5, 9:20 tutarlılığı), `GameFactory.IsSlotEmptyShared` / `GetOccupyingTower` ortak doluluk kuralı (`B13`) ve ölüm/merge/geri dönüşümde `GameFactory.RemoveTower` / `RemoveEnemy` temizliği (`B12`) tamamlandı.

- [x] **Adım 5. İlerleme, Yıldızlar ve Tahta Durumunu `PlayerData` ile Geri Kurma (`İ06`)**
  * **Yapılanlar:** `PlayerData` (`HighestUnlockedLevel`, `CurrentLevelNumber`, `LevelStars`, `PermanentUpgrades`, `BoardTowers`), `SaveManager.RecordLevelVictory`, `CurrencyManager.ApplyFromPlayerData` ve `GameManager.CaptureBoardToPlayerData` / `RestoreBoardFromPlayerData` bağlandı.

- [x] **Adım 6. Giriş Kilidi, İlk Android Test Build'i, Oturum Yönlendirme ve Pause/Hesap Silme (`İ09`, `B14, B16`)**
  * **Yapılanlar:**
    * `IAuthenticationService`, `FirebaseAuthenticationService`, `AuthenticationManager` paylaşılan `_sharedInitTask` + `Dispose`/`Shutdown`, `AuthenticationUIController` UI işlem kilidi (`B14`).
    * `EditorBuildSettings.asset` sahne listesi (`Trail.unity`), Android & iOS `FIREBASE_ENABLED`, `com.sortaxz.game` kimliği ve `BuildTools.BuildAndroidTest` ile Android APK üretimi (`B16`).
    * `AuthenticationUIController.InitializeStartupRouteAsync()` (`4b8900e`): Önceden giriş yapmış oyuncuda `SignIn` ekranını atlayıp oturumu geri yükleyerek doğrudan `GamePlay`'e geçer; oturum yoksa `SignIn` açar. *(Not: İlk açılışta oturumsuz oyuncuyu doğrudan Misafir olarak içeri sokma kuralı Adım 9'da yapılacaktır.)*
    * `PauseMenuController` (`22bbca3`): Oyun içi Pause/Resume/Restart ve çift onaylı Tam Hesap Silme (Firebase + yerel `.save`/`.bak` + `PlayerPrefs` + session temizliği → `SignIn` dönüşü).

- [x] **Adım 7. Çift Katmanlı Ekonomi Sistemi (`RunGold` + Kalıcı `MetaGold` & `Gems`)**
  * **Yapılanlar:** `CurrencyManager.cs` ve `EconomySettingsSO.cs` içinde bölüm içi kazanılan ve **yenilgide sıfırlanan (`ResetRunGold`)** `RunGold` ile zaferde biriken (`ConvertRunGoldToMetaOnVictory`) kalıcı `MetaGold`/`Gems` ayrımı kuruldu; `GameplayData.StartingRunGold` eklendi.

- [x] **Adım 8. Son UI & Etkileşim Düzeltmeleri (`e3e2a8a`, `3b0187a`)**
  * **Yapılanlar:** Seçim/yerleşimde Upgrade Toast kapanması, sıkı altın harcama doğrulaması, görünür aktif slot drop doğrulaması, `Managers` duplicate singleton koruması ve sosyal giriş butonları için Editor/Development yedek misafir akışı eklendi.

### Bugüne Kadar Yapılmayanlar / Eksik Kalan Başlıca Alanlar (Özet)

* **İlk Açılış & Öğretici:** Otomatik Misafir girişi, hazırlığı erken başlatma (`Adım 9`, `K01`) ve mikro-öğretici + merge önizleme (`Adım 10`) tamamlandı. Analizi yapılan tutorial paketinin görsel sunuma bağlanması **Adım 10A** olarak bekliyor; ayrıntılı şartname [tutorial entegrasyon planında](Docs/Tutorial_Asset_Analizi_ve_Entegrasyon_Plani.md).
* **Game Feel & Ayarlar:** Vuruş/kritik/blok `FloatingText`, merge VFX/SFX, boss ekran titremesi, sürükleme slot vurgusu, gerçek Settings ekranı (müzik/SFX/titreşim/efekt şiddeti), prefab `onlyFireInActiveSlot` YAML senkronu (`Adım 11`).
* **Taktik Savaş & İçerik:** Dinamik slot artma/azalma (`Adım 12`), koridor tehlike öngörüsü (`Adım 13`), kule rolleri (`ApplySlow`/AoE/Zırh Delici) + ateş disiplini (`Sürekli/Seçici`) + kalkan eskortu (`Adım 14`), **Barikat prototipi** + özel yetenek kartları (`Adım 15`), boss patternleri (`Adım 16`), ücretli bot çağırma + slot odaklama + ikmal/enkaz rölesi + doktrin (`Adım 17`), `C03/C05/C10` sabit meydan okumalar + Seviye 10+ imza dalgalar (`Adım 18`).
* **Meta İlerleme & İçerik Genişleme:** Kalıcı geliştirme (`Upgrade`/`Shop` işlevselliği) + savunma arşivi/ustalık kartları (`Adım 19`), günlük ödül/görevler + Seviye 11–100 açılımı (`Adım 20`), Rütbe sistemi (`Adım 21`), Silah Atölyesi (`Adım 22`), Hibrit Ordu sekmesi (`Adım 23`).
* **Gelir & Yayın Kapısı:** Silah skinleri (`Adım 24`), Ödüllü Reklam (`Adım 25`), IAP/Billing (`Adım 26`), Oto-Yükseltme (`Adım 27`), Gerçek Sosyal SDK tokenları (`Adım 28`), Firebase Analytics + gizlilik izni + hata izleme (`Adım 29`), TR/EN yerelleştirme + erişilebilirlik + varlık lisans matrisi (`Adım 30`), performans profilleme + 16 maddelik yayın QA matrisi (`Adım 31`), mağaza paketi + staged rollout (`Adım 32`).

---

## 3. Sıradaki Aşamalar ve Düzenli Yürütme Listesi (Faz 2 → Faz 6)

> **Kural:** Her adım sırayla uygulanır, derlenir, ilgili testler (`MergeShooterAcceptanceTests` + `SaveSystemResilienceTests` + yeni özellik testleri) çalıştırılır ve ardından `[x]` işaretlenir.

### FAZ 2 — İlk 30 Saniye, Açılış Akışı, Öğretici ve Game Feel (`Öncelik: P1`)
*Hedef: Oyuncuyu ilk 30 saniyede yakalamak, sürtünmesiz giriş + mikro-öğretici + yüksek vuruş tatmini ile D1 Retention ≥ %35 hedeflerine çıkmak.*

- [x] **9. Sürtünmesiz İlk Açılış (Zero-Friction First Open) ve Hazırlık Akışı Kararı** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Tamamlanan (11 Aralık 2026):** `AuthenticationManager.TryRestorePreviousSessionAsync` ilk açılışta (açık çıkış veya hesap silme yapılmamışsa) Login duvarı göstermeden otomatik Misafir oturumu açar; ağ/Firebase başlatma başarısız olursa `ActivateOfflineGuestFallback()` ile yerel misafir kimliği (`Auth_LocalGuestId`) oluşturup oyuna geçirir. Açıkça `SignOut()` veya `DeleteAccountAsync()` sonrasında `Auth_RequireExplicitSignIn` bayrağı ile `SignIn` ekranına yönlendirir.
  * **Ekler:** Sosyal hesap bağlama (`LinkGoogle/Facebook/AppleAccountAsync`) ilk kez bağlandığında tek seferlik **+50 Elmas** (`TryGrantAccountLinkReward`) verir; `PauseMenuController` üzerinde misafir oyuncular için `OpenAccountLinkingFromPause` (Seviye 3+ vurgulu) ve `GameManager.BeginCombatNow()` (`K01` hazırlık evresini anında başlatma) eklendi.
  * **Doğrulama:** Unity EditMode **67/67** test geçti (`AuthFlow_StartupRoute_ZeroFrictionGuestOnFirstOpen_AndOpensSignInAfterExplicitSignOut` ve `AuthFlow_AccountLinkReward_GrantsOneTime50Gems_AndPreventsDuplicateClaim` dahil).

- [x] **10. Etkileşimli Mikro-Öğretici (Seviye 1 & 2) ve Merge Önizleme Rehberi (`NEW-FEATURE-003`)** — `Model: Gemini 4 Hydrogen (High)`
  * **Tamamlanan (11 Aralık 2026):**
    * **Merge Önizleme & Boşalacak Hat Uyarısı:** `GameManager.TryGetMergePreview`, `TowerMovementController.OnDragPreviewUpdated`/`OnDragPreviewCleared` ve `MergePreviewController` eklendi. Sürükleme sırasında geçerli eşleşmede üst tier + hasar artışı (`T1+T1 → T2`), Tier 10 sınırında `MAX TIER (10)` uyarısı ve aktif savaş koridoru boşalacaksa `HAT X BOŞALIR!` uyarısı non-blocking olarak gösterilir.
    * **Etkileşimli Mikro-Öğretici:** `MicroTutorialController` + `PlayerData.TutorialCompleted`/`TutorialStep` eklendi. Seviye 1 & 2'de kesin sırayla (`1/3 Sürükle → 2/3 Satın Al → 3/3 Birleştir`) el/ok animasyonuyla yönlendirir; öğretici aktifken (`IsTutorialBlockingCombat`) düşman dalga üretimi ve savaş geri sayım sayacı duraklatılır, tamamlandığında veya kalıcı `Atla (Skip)` düğmesine basıldığında savaş başlar (`Trail.unity` sahnesine `MergePreviewSystem` & `MicroTutorialSystem` olarak kaydedilmiştir).
  * **Doğrulama:** Unity EditMode **70/70** test geçti (`Step10_MergePreview_ValidMerge_MaxTier_And_VacatedActiveLane_CalculatesCorrectly` ve `Step10_MicroTutorial_Level1And2_GuidesDragAndMerge_And_SkipPersists` dahil).

- [x] **10A. Tutorial Asset Görsel Entegrasyonu (Adım 10'a bağlı alt iş)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Tamamlanan (11 Aralık 2026):** `Tutorial_Assets.zip` içinden seçilen 4 Type 2 PNG (`Hand1`, `Hand2`, `Arrow`, `Circle`) [`Assets/Art/UI/Tutorial/CraftPix/`](Assets/Art/UI/Tutorial/CraftPix/) altına import edildi (Sprite 2D/UI, Single, alpha, mipmap/ReadWrite kapalı). [`TutorialPointerPresenter.cs`](Assets/Scripts/UI/Tutorial/TutorialPointerPresenter.cs) ve [`MicroTutorialOverlay.prefab`](Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab) oluşturuldu; parmak ucu pivotları (`Hand1: (0.242, 0.958)`, `Hand2: (0.407, 0.905)`) ortak `HandTipPivot` altında hizalandı. `MicroTutorialController` sürükleme (`OnDragPreviewUpdated`/`Cleared`) ve pause (`OnPauseOpened`/`Closed`) olaylarında yalnızca işaretçiyi gizleyecek şekilde bağlandı; [`SetupLevelFlowUIEditor.cs`](Assets/Scripts/Game/Editor/SetupLevelFlowUIEditor.cs) ile `Trail.unity` sahnesine idempotent kurulum ve [`Assets/Scripts/UI/Tutorial/README.md`](Assets/Scripts/UI/Tutorial/README.md) eklendi.
  * **Doğrulama:** Unity EditMode **71/71** test geçti (`Step10A_TutorialVisualPresenter_NonBlocking_DragAndPauseHiding_And_Fallback` dahil); hedef mobil cihaz dokunmatik kontrolü yayın öncesi cihaz QA'sında doğrulanacaktır.

- [ ] **11. Görsel/İşitsel Tatmin (Game Feel, SFX/VFX, Vuruş FloatingText), Ayarlar ve Prefab Eşitleme (`B08`, `İ08`)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:**
    * Merge anında parıltı VFX + tatmin edici SFX, ateş/vuruş/ölüm/buton SFX'leri.
    * Düşman vuruşlarında hasar / kritik / blok / zırh `FloatingText` (mevcut `RewardVFXManager` sadece top-bar ödül popup'ı basmaktadır; sahne içi düşman vuruş metni ayrı eklenir).
    * Boss gelişinde kısa ekran titremesi; sürükleme sırasında geçerli/merge edilebilir slot vurgusu.
    * Ayarlar ekranına müzik, SFX, titreşim ve efekt yoğunluğu tercihlerini (`PlayerData.Settings`) bağla.
    * `B08` temizliği: `Tower1..10_Prefab.prefab` YAML içinde `onlyFireInActiveSlot: 1` olarak hizala (runtime davranışıyla %100 eşitle).
  * **Kabul Ölçütü:** Ayarlar kapatılıp açıldığında korunur; düşman vuruşları ve merge anı net ses/görsel geri bildirim üretir.

- [ ] **12. Seviyeye Entegre Dinamik Slot Artma / Azalma** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** `GameplayData` içine `activeLaneCount`, `unlockedGridSlots` ve `lockedSlotIndices` alanlarını ekle (Seviye 1–2: sade başlangıç örn. 3–4 koridor + 6 grid; Seviye 3–5: 4–5 koridor + 9 grid; Seviye 6+: 6 koridor + 12 grid).
  * **Kilitli / Enkaz Slotlar:** Belirli meydan okuma bölümlerinde kilitli slotları "Kilit İkonu + `RunGold` Açma Maliyeti" ile sun.
  * **Kabul Ölçütü:** Kapalı/kilitli slotlara sürükleme ve kule üretimi engellenir; `RunGold` ile açılan slot anında aktifleşir; `AllLanesLost` yalnızca aktif koridorlar üzerinden doğru hesaplanır.

**Faz 2 Çıkış Ölçütü:** Yeni oyuncu ilk 30 saniyede oyuna sürtünmesiz giriyor, mikro-öğretici ve görsel/işitsel geri bildirimle Seviye 1–2'yi akıcı oynuyor.

---

### FAZ 3 — Taktik Savaş Derinliği, Yeni Mekanikler ve İlk 10 Bölüm Dengesi (`Öncelik: P1`)
*Hedef: Oyunu sıradan merge kule oyunlarından ayırmak, Barikat + Yetenek Kartları + Rol/Ateş/Boss derinliğini kurmak ve ilk 10 bölümü + 3 meydan okumayı dengelemek.*

- [ ] **13. Koridor Tehlike Öngörüsü (`Lane Telegraphing` / `NEW-FEATURE-002`)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:** Her koridorun (`EnemyRoads_0..5`) üst kenarında **tek gerçek spawn planından** beslenen 2–4 sn ön uyarı şeridi/ikonu ekle (İzci / Hızlı Koşucu / Zırhlı Tank / Mini-Boss / Boss + kalan süre). Rengin yanında mutlaka ikon/şekil kullan (erişilebilirlik); kapalı hatta yönelen düşman uyarısını güncelle; pause ile saat donsun.
  * **Kabul Ölçütü:** Önizleme ile gerçek spawn sırası ve koridoru %100 eşleşir (0 kayıp/uyuşmazlık).

- [ ] **14. Kule Rolleri, Ateş Disiplini ve Düşman Sinerjileri (`NEW-FEATURE-005` & `006`)** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:**
    * Mevcut `EnemyMovementController.ApplySlow` ve `Projectile` alan/delme altyapısını kullanarak en az 3 belirgin kule rolü oluştur: **Yavaşlatıcı (Buz/Şok)**, **Alan Hasarı (Topçu/Havan)**, **Zırh Delici (Keskin Nişancı/Plazma)**.
    * **Ateş Disiplini (`NEW-FEATURE-005`):** Kule/HUD için iki ateş modu ekle — **Sürekli** (varsayılan) ve **Seçici** (şarjörü zırhlı/ağır/boss hedeflere saklar; reload ve ammo saatinden istismarsız çalışır).
    * **Kalkan Eskortu (`NEW-FEATURE-006`):** Yakındaki diğer düşmanlara zırh/kalkan aurası veren eskort düşmanı ekle; eskort ölünce aura sıfır sızıntıyla kalksın.
  * **Kabul Ölçütü:** Her rol ve ateş modu ölçülebilir taktik fark üretir; eskort ölümünde aura kalıntısı kalmaz.

- [ ] **15. Barikat Prototipi (`Docs/Merge_Shooter_Barikat_Plani.md`) ve Özel Yetenek Kartları** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:**
    * **Bölüm 1 — Barikat (`B01–B06`, `T01–T13`):** Oyuncunun seçtiği tek ayakta koridorda düşman ilerlemesini ve yeni saldırıları **3 oyun saniyesi** durduran taktik engel (bölüm başı 1 ücretsiz hak; mevcut stun/slow/knockback zamanlayıcılarından bağımsız; pause'da donar, iptal ve sürükleme çakışma korumalı).
    * **Bölüm 2 — Özel Yetenek Kartları:** `AbilityCardDataSO`, `AbilityCardManager` ve 2–3 yuvalı `AbilityBarUI` ile bekleme süreli aktif kartları ekle: **Ateş Topu (AoE + Yanma)**, **Havan (Armor Shred)**, **Ok Yağmuru (Hızlı Koşucu Temizliği)**, **Buz Şoku (Global Slow)**.
  * **Kabul Ölçütü:** Barikat `T01–T13` kabul senaryoları ve yetenek kartı bekleme/etki/temizlik testleri hatasız geçer.

- [ ] **16. Gerçek Boss ve Mini-Boss Mekanikleri (Seviye 5 & 10 — `NEW-FEATURE-009` & `Icerik.md`)** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** Seviye 5 (Mini-Boss) ve Seviye 10 (Dragon Overlord) için yalnızca yüksek HP yerine: 4 sn koridor uyarısı, periyodik **zırh/azaltılmış hasar** evresi (%50 hasar azaltma), açık görsel işaretli **zayıflık penceresi** (+%50 hasar) ve kısa hızlanma/koridor darbesi ekle. Boss ihlali doğrudan yenilgi sayılır.
  * **Kabul Ölçütü:** Boss fazları savaş saatine bağlı ve tekrar denemede deterministik çalışır; renksiz/ikonlu zayıflık işareti net okunur.

- [ ] **17. Taktik Müdahale Paketi: Ücretli Bot Çağırma, Slot Odaklama, İkmal / Enkaz Rölesi ve Doktrin (`NEW-FEATURE-007 & 008`)** — `Model: Gemini 4 Neon (Medium)`
  * **Kapsam:**
    * **Ücretli Bot Çağırma & Slot Odaklama:** `RunGold` ile bölüm başına sınırlı (`MaxPaidBotCallsPerLevel`) ekstra ödüllü bot dalgası çağırma ve kullanılmayan bir aktif slotu isteğe bağlı kapatıp kalan aktif kulelere +%15 atış hızı/hasar yoğunlaştırma.
    * **İkmal / Enkaz Rölesi (`NEW-FEATURE-008` + `Ekonomi.md`):** Kapanmış bir koridoru bölümde bir kez kurtarma (kaynak kiti veya iki yedek kule/bedel fedasıyla geri açma — tek hak, güvenli alan şartı, sıfır çoğaltma açığı).
    * **Dalga Arası Doktrin (`NEW-FEATURE-007`):** İlgili görev/bölümlerde dalga geçişinde iki yan oyun tarzı sun (**Gezici Batarya** vs **Mevzi** — ikisi birleşmez, kalıcı P2W çarpanı vermez).
  * **Kabul Ölçütü:** Kilitli/kapalı işlem spam'i çift kaynak üretmez; tüm mekanikler tek tur/kapanış sonrası temiz sıfırlanır.

- [ ] **18. İlk 10 Bölüm + 3 Sabit Meydan Okuma (`C03, C05, C10`) Dengesi ve İmza Dalgalar (Seviye 10+)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:**
    * `Docs/Yayin-Plani/Icerik.md` kurallarına göre ilk 10 bölümde DPS/TTK, kule/düşman sayıları ve `BALANCE_README.md` merge avantaj eğrisi (Tier 7→8, 9→10 dahil her adımda `1×Tier(N+1) > 2×Tier(N)`) düzeltilir; her bölüm için en az **2 geçerli ücretsiz çözüm** doğrulanır.
    * **3 Sabit Meydan Okuma (`C03` aynalanmış hat, `C05` gecikmeli koşucu, `C10` kaydırılmış ağır hat):** Kişisel rekor (süre/kalan hat) ve ücretsiz amblem parçası ödülüyle bağlanır.
    * **Seviye 10+ İmza Dalga Desenleri (`WavePatternType`):** Çift Kanat Baskını, Kalkanlı Konvoy, Bölünen Sürü tanımlanır.
  * **Kabul Ölçütü:** 10 ana bölüm + 3 meydan okuma deterministik schedule ile oynanabilir ve kazanılabilir durumdadır.

**Faz 3 Çıkış Ölçütü:** Oyun taktiksel karar derinliğiyle benzerlerinden net ayrışır; ilk 10 bölüm ve 3 meydan okuma ücretsiz çözümlerle dengelenmiştir.

---

### FAZ 4 — Kalıcı Meta İlerleme, Rütbe, Atölye/Ordu ve 100 Seviye İçerik Açılımı (`Öncelik: P2`)
*Hedef: Bölüm dışı uzun vadeli hedef oluşturmak, `MetaGold` / `Gems` ekonomisini bağlamak ve Seviye 11–100 içeriğini kademeli açmak.*

- [ ] **19. Bölümler Arası Kalıcı Geliştirme (`Upgrade`/`Shop`) ve Savunma Arşivi / Ustalık Kartları (`NEW-FEATURE-010`)** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** Sahnede görsel kabuğu bulunan `Upgrade` ve `Shop` ekranlarını işlevsel hale getir (`MetaGold`/`Gems` ile kalıcı başlangıç statları/kitler açma; `PlayerData.PermanentUpgrades` kaydı). Düşman tanıtım arşivi + seviye başı 3 tekrar oynanabilir **Ustalık Hedefi** (örn. "≥4 koridorla bitir", "Boss'u zayıflık penceresinde yen" — tek seferlik ödül).
  * **Kabul Ölçütü:** Yetersiz bakiye reddedilir, ödüller yeniden açınca çoğalmaz.

- [ ] **20. Günlük Ödüller, Mini Görevler ve 100 Seviyenin Kademeli Açılımı (`LEVELS_100_MASTER_DATA.json`)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:**
    * Günlük giriş ödülü ve mini görevler ("50 Düşman Yok Et", "10 Merge Yap", "3 Yıldızla Geç") ile düzenli elmas/meta kazanımı.
    * [`LEVELS_100_MASTER_DATA.json`](LEVELS_100_MASTER_DATA.json) içindeki 10 biyomu (Seviye 11–30, 31–60, 61–100) `LevelDataImporter` / `generate_all_100_levels.ps1` üzerinden kademeli oyuna aç; her 10'lu dünya paketini oynanabilirlik ve prefab/ID doğrulamasından geçir.
  * **Kabul Ölçütü:** Katalog doğrulaması null prefab, hatalı ID veya kazanılamaz bölüm üretmez.

- [ ] **21. Rütbe Sistemi ve Rütbeye Özel Silahlar** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** `RankDatabaseSO`, `RankManager` ve `PlayerData` (`RankId`, `RankXP`, `UnlockedRankWeaponIds`) ile 8 kademeli rütbe ilerlemesi (*Acemi Er → General*) ve rütbeye bağlı özel silah/kule kilit açılımları (`TowerDataSO.RequiredRankLevel`).
  * **Kabul Ölçütü:** Rütbe XP zafer/görevle artar, kilitli silah rütbe gelmeden açılamaz ve kayıtta korunur.

- [ ] **22. Silah Atölyesi (Modüler Silah İnşası) ve Atölye Silahıyla Oyuna Başlama** — `Model: Gemini 4 Neon (Medium)`
  * **Kapsam:** `WeaponPartSO`, `CustomWeaponBlueprint` (`PlayerData` serileştirmeli) ve `WeaponWorkshopController` ile **Gövde + Namlu + Çekirdek** parçalarından özel imza silahı üret; kuşanan silah her bölüm başında `MergeGrid` Slot 0'da başlangıç silahı olarak doğsun.
  * **Kabul Ölçütü:** Atölye silahı kayıt/restore sonrası korunur ve bölüm başında dinamik `TowerData` profiliyle sahnede doğru çalışır.

- [ ] **23. Ordu Sekmesi (Asker Operatörler & Kalıcı Yükseltme — Hibrit Model)** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** Mevcut 10 kule prefabını çöpe atmadan "Ordu & Atölye" ana sekmesi altında `Ordu / Birlikler` alt sekmesini ekle: kulelerin yanında/üstünde açılabilen asker operatör birimleri ve temel stat yükseltmeleri.
  * **Kabul Ölçütü:** Hibrit ekranlar mevcut kule/atölye akışını bozmaz, UI karmaşası olmadan mobil ekrana sığar.

**Faz 4 Çıkış Ölçütü:** Oyuncunun 7+ gün boyunca geri dönmesini sağlayan kalıcı meta döngüsü, 100 seviye altyapısı, rütbe ve atölye/ordu sistemi eksiksiz çalışır.

---

### FAZ 5 — Monetization (Pay-to-Win Olmayan Gelir), Kozmetik ve Konfor (`Öncelik: P2/P3`)
*Hedef: Ücretsiz oyuncunun tüm oynanışa erişimini koruyarak sürdürülebilir gelir üretmek.*

- [ ] **24. Silahlara Skin Sistemi ve Karakol Atölyesi Kozmetik Setleri** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:** `TowerSkinDataSO` (`Sprite`, `BeamColor`, `BulletSprite`, `UnlockCostGems/IAPId`) ve `TowerVisualController.ApplySkin` ile istatistik/hitbox bozmayan kozmetik özelleştirme. Ücretsiz 3 renk + amblem koleksiyonu (`Ekonomi.md`) ve **Karakol Atölyesi** setlerini (`Ticari.md`) bağla.
  * **Kabul Ölçütü:** Sahiplik `PlayerData`'da kalıcıdır; savaş içinde skin siluet ve uyarı okunurluğunu bozmaz.

- [ ] **25. Ödüllü Reklamlar (Rewarded Video Ads)** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** Zafer ekranında **2x Meta Altın**, yenilgide tek seferlik **Son Şans / Canlandırma (+15 sn & koridor kurtarma)** ve acil durumda **Ücretsiz Kule Teklifi** noktalarını reklam SDK adaptörüyle (ve çevrimdışı/reklam hazır değilse güvenli UI geri bildirimiyle) bağla.
  * **Kabul Ölçütü:** Reklam iptal/hata durumunda ödül verilmez; tek turda aynı ödül iki kez alınamaz.

- [ ] **26. Uygulama İçi Satın Alma (Google Play Billing / IAP)** — `Model: Gemini 4 Neon (High)`
  * **Kapsam:** **No-Ads Paketi**, Seviye 3 sonrası tek seferlik **Başlangıç Paketi** ve **Karakol Atölyesi** (non-consumable) ürünlerini bağla. `Docs/Yayin-Plani/Ticari.md` kurallarına tam uy: `pending → purchased → atomik sahiplik ledger → acknowledge → restore → iade (refund) halinde yalnız kozmetiği kaldırma`. Mağaza satışları hazır olana kadar özellik bayrağıyla kontrollü tutulur.
  * **Kabul Ölçütü:** 20 tekrarlı callback, ağ kopması, yeniden kurulumda Restore ve iade senaryolarında çift/eksik teslim 0.

- [ ] **27. Oto Yükseltme (Auto-Upgrade Yardımcısı)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:** Yoğun dalgalarda `RunGold` eşiğe ulaştığında aktif hattaki en uygun kuleyi otomatik yükselten aç/kapa yardımcı (`AutoUpgradeController`). Seviye 5'te kısa ücretsiz deneme, sonrasında ödüllü reklam (1 bölüm) veya No-Ads/VIP paketiyle kalıcı açılış.
  * **Kabul Ölçütü:** Sadece açıkken ve `RunGold` yeterliyken harcama yapar; manuel kontrolle çakışmaz.

---

### FAZ 6 — Sosyal Giriş, Analitik, Uyumluluk ve Yayın Kabul Kapısı (`Öncelik: P0 Yayın Kapısı`)
*Hedef: Canlı mağaza yayını (Google Play / App Store) öncesi sıfır P0/P1 hata, tam uyumluluk, performans ve ölçüm doğrulaması.*

- [ ] **28. Gerçek Sosyal Giriş SDK'ları ve Bulut Hesap Bağlama Doğrulaması (`İ09`)** — `Model: Gemini 4 Neon (Medium)`
  * **Kapsam:** Google Sign-In, Facebook ve Apple Sign-In native token akışlarını `AuthenticationUIController` içine bağla (editör yedek fallback'i Release build'de kapatılır); misafir hesaptan sosyal hesaba UID kaybetmeden geçiş (`LinkGoogle/Apple/FacebookAccountAsync`) ve canlı Firebase Realtime Database güvenlik kurallarını gerçek cihazda doğrula.
  * **Kabul Ölçütü:** İki cihazda A↔B hesap geçişi ve yeni cihazda buluttan tam restore canlı Firebase üzerinde doğrulanır.

- [ ] **29. Firebase Analytics Hunisi, Gizlilik İzni (Consent) ve Hata İzleme (`İ09`)** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:** `first_open`, `level_start`, `level_complete`, `level_fail` (`TimeOut`/`AllLanesLost`/`EnemyTargetNotReached`), `offer_view`, `ad_rewarded_watched`, `iap_purchase_verified` ve `cosmetic_used` olaylarını (`Ticari.md` ölçüm sözleşmesi) Firebase Analytics'e gönder. Kullanıcı izni olmadan telemetri gönderme; üretim sürümünde yapılandırılmış hata izleme (Crashlytics / log filtreleme) ekle.
  * **Kabul Ölçütü:** Aynı sonuç/satın alma mantıksal ID ile tek kez sayılır; mağaza token'ı analitiğe sızmaz; izin kapalıyken gönderim 0.

- [ ] **30. Yerelleştirme (`TR/EN`), Erişilebilirlik ve Varlık Lisans Matrisi (`Test.md`)** — `Model: Gemini 4 Hydrogen (Medium)`
  * **Kapsam:**
    * Türkçe/İngilizce (`TR/EN`) metin anahtarları, mağaza yerel para birimi gösterimi ve %40 metin uzatma taşma kontrolü.
    * En az 48dp dokunma hedefi, renk körlüğüne karşı ikon/şekil desteği, tek el ve erişilebilirlik kontrolleri.
    * Dağıtılan tüm görsel (PNG), ses, font ve shader varlıkları için kaynak/lisans/izin matrisini çıkar; belirsiz varlıkları değiştir.
  * **Kabul Ölçütü:** Tüm yayın metinleri taşmasız okunur; lisanssız/belirsiz varlık sayısı 0.

- [ ] **31. Performans Profilleme, Uzun Oturum Dayanıklılığı ve 16 Maddelik Yayın QA Matrisi (`İ10`, `Test.md`)** — `Model: Gemini 4 Neon (High)`
  * **Kapsam:**
    * En düşük hedef cihazda 15–30 dk kesintisiz oturum: **30 fps / p95 kare süresi ≤ 33.3 ms**, 20 tekrar sonunda GC sonrası bellek artışı ≤ %10; profiler kanıtına göre yalnız gerçek darboğazlarda pool/non-alloc optimizasyon.
    * 9:16, 19.5:9, 20:9 ve çentikli ekranlarda Safe Area ve sürükleme doğrulaması.
    * [`Docs/Yayin-Plani/Test.md`](Docs/Yayin-Plani/Test.md) içindeki **16 zorunlu yayın kapısı** (kesinti/atomik kayıt, sahne geçiş sızıntısı, pause/arka plan, ödeme/iade, offline/online geçiş) koşulup kanıt tablosu doldurulur.
  * **Kabul Ölçütü:** Açık P0 ve P1 hata sayısı **0**.

- [ ] **32. Mağaza Yayını (AAB/IPA), Kademeli Dağıtım ve *(Opsiyonel V2)* Deneysel Özellik Değerlendirmesi** — `Model: Gemini 4 Hydrogen (High)`
  * **Kapsam:**
    * İmzalı Android AAB (**Target API 36+**, sürüm kodu, Play Console Veri Beyanı, destek URL, gerçek cihaz ekran görüntüleri) ve gerekirse iOS IPA üretim paketi; iç test kanalı üzerinden kurulum/güncelleme testi; ilk 48 saat kademeli yayın (`Staged Rollout`).
    * *(Yalnızca V1 yayın metrikleri kanıtlandıktan sonra değerlendirilecek opsiyonel V2 fikirleri — [`Docs/GameDiscovery-2026-11-05/10_FUTURE_EXPANSION_IDEAS.md`](Docs/GameDiscovery-2026-11-05/10_FUTURE_EXPANSION_IDEAS.md)):* `NEW-FEATURE-011` Sabit Tohumlu 3 Duraklı Sefer ve `NEW-FEATURE-012` Merge Kondansatörü (prototip kapısından geçmezse kapalı tutulur).

---

## 4. Netleştirilmiş ve Bekleyen Ürün Kararları (Karar Kaydı)

| Konu | Karar / Durum | Nerede Uygulanır? |
| :--- | :--- | :--- |
| **Ekonomi Modeli** | Çift katmanlı: `RunGold` bölüm içi kazanılır ve yenilgide sıfırlanır; `MetaGold` & `Gems` kalıcıdır. | **Uygulandı (Adım 7)** |
| **Merge Can & Upgrade Aktarımı** | Birleşen kule tam canla (`MaxHealth`) doğar; upgrade aktarımı `EconomySettings.CalculateMergedUpgradeLevel` ile hesaplanır. | **Uygulandı (Adım 3)** |
| **Hazırlık Alanı Güvenliği** | `MergeGrid` güvenli hazırlık alanıdır; yalnızca `ActiveTowersBG` slotlarındaki kuleler ateş eder ve hedef olur (`onlyFireInActiveSlot = true`). | **Runtime Uygulandı (Adım 1); Prefab YAML eşitlemesi Adım 11** |
| **Kaybetme Koşulları** | `AllLanesLost` (tüm aktif koridorlar yıkılırsa), `TimeOut` (süre biterse), `EnemyTargetNotReached` (dalgalar bittiğinde hedef düşmana ulaşılamazsa). | **Uygulandı (Adım 1)** |
| **İlk Açılış & Hazırlık Süresi** | İlk açılışta Login duvarı olmadan otomatik Misafir (çevrimdışı yerel fallback dahil) ile doğrudan oyuna girilir; açık çıkış/hesap silme sonrası `SignIn` açılır. `GameManager.BeginCombatNow()` ile isteğe bağlı hazırlık/başlat akışı desteklenir. | **Uygulandı (Adım 9)** |
| **Asker / Ordu Sekmesi** | Mevcut 10 kule prefabını çöpe atmadan Hibrit "Manga & Silah Atölyesi" modeli uygulanacak. | **Planlandı (Adım 23)** |
| **Sefer & Kondansatör (`011, 012`)** | V1 çekirdeğe dahil değil; yalnızca V1 yayın ve oyuncu kanıtı sonrası V2 kapısından geçerse açılacak. | **Opsiyonel V2 (Adım 32)** |
