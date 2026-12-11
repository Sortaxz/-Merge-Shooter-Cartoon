# 🚀 Proje Geliştirme ve Hata Düzeltme Günlüğü (Development & Bugfix Changelog)

Bu belge, **Merge Shooter Cartoon** projesi kapsamında gerçekleştirilen tüm mimari revizyonları, yeni özellikleri ve hata düzeltmelerini (bug fix) tarih ve saat damgalarıyla kayıt altına almak üzere oluşturulmuştur.

---

## 📌 Kayıt Standartları
* **Tarih Formatı:** `YYYY-MM-DD HH:mm:ss (GMT+3)`
* **Sınıflandırma:**
  * 🛠️ **[GELİŞTİRME]**: Yeni özellik, mimari iyileştirme, refactoring veya performans optimizasyonu.
  * 🐞 **[BUG FIX]**: Kritik hata, bellek sızıntısı (memory leak), çakışma (race condition) veya mantık hatası düzeltmesi.

---

## 📅 [2026-10-24 17:56:10] — Kapsamlı Mimari Revizyon ve Hata Düzeltmeleri Raporu

### 🛠️ Geliştirme Raporu (Improvements)

#### 1. `GameManager` Singleton ve Global Erişim Mimarisi
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
* **Kategori:** Mimari & Tasarım Deseni
* **Açıklama:**
  * `GameManager` sınıfına thread-safe ve sahneler arası güvenli **Singleton Deseni (`Instance`)** kazandırıldı.
  * `Awake()` ve `OnDestroy()` yaşam döngülerinde sahnede tekil örnek olması garanti altına alındı. Birden fazla kopya oluşması durumunda otomatik uyarı verilerek fazlalık nesneler yok edilir.
* **Sağlanan Fayda:** UI, ses ve diğer alt sistemler `GameManager.Instance` üzerinden doğrudan ve güvenli bir şekilde oyun durumuna erişebilir hale getirildi.

#### 2. Olay Tabanlı Mimari (Observer Pattern & Events)
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosyalar:** [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs), [`Assets/Scripts/Game/GameFactory.cs`](Assets/Scripts/Game/GameFactory.cs)
* **Kategori:** Gevşek Bağlantı (Loose Coupling)
* **Açıklama:**
  * Kule ve düşman oluşturulduğunda veya sahneden kaldırıldığında tetiklenen Action delegateleri eklendi:
    * `OnTowerSpawned`, `OnEnemySpawned`
    * `OnAllTowersSpawned`, `OnAllEnemiesSpawned`
    * `OnTowerSpawnProgress(current, total)`, `OnEnemySpawnProgress(current, total)`
    * `OnTowerCreated`, `OnEnemyCreated`, `OnTowerRemoved`, `OnEnemyRemoved`
* **Sağlanan Fayda:** UI barları, sayaçlar, ses efektleri ve VFX sistemleri `GameManager` veya `GameFactory` kodlarını kirletmeden doğrudan event'lere abone olarak çalışabilir.

#### 3. `IGameFactory` Soyutlama Arayüzü (Dependency Inversion Principle)
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosyalar:** [`Assets/Scripts/Game/IGameFactory.cs`](Assets/Scripts/Game/IGameFactory.cs), [`Assets/Scripts/Game/GameFactory.cs`](Assets/Scripts/Game/GameFactory.cs)
* **Kategori:** SOLID & Test Edilebilirlik
* **Açıklama:**
  * Fabrika operasyonları için `IGameFactory` arayüzü tanımlandı.
  * `GameManager`, somut `GameFactory` sınıfına doğrudan sıkı sıkıya bağlanmak yerine `IGameFactory` sözleşmesine bağlandı.
* **Sağlanan Fayda:** Gelecekte Object Pooling (Nesne Havuzu) veya sahte test fabrikaları (Mock Factory) eklenmek istendiğinde `GameManager` kodunu değiştirmeden fabrika enjekte edilebilir.

#### 4. Kapsamlı ve Sıfır Alokasyonlu Nesne Sorgulama Metotları
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/GameFactory.cs`](Assets/Scripts/Game/GameFactory.cs)
* **Kategori:** Performans & Temiz Kod
* **Açıklama:**
  * Fabrika tarafından üretilen nesneleri sorgulamak için LINQ alokasyonu yapmayan yüksek performanslı metotlar eklendi:
    * `TryGetTower(id, out tower)`, `TryGetEnemy(id, out enemy)`
    * `GetTowerAtSlot(slot)`
    * `GetAllTowers(onlyActive)`, `GetAllEnemies(onlyActive)`
    * `GetTowers(predicate)`, `GetEnemies(predicate)`
    * `GetCreatedObjects<T>()` generic sorgusu
* **Sağlanan Fayda:** GC (Garbage Collector) baskısı azaltıldı, kod okunabilirliği ve geliştirici ergonomisi artırıldı.

---

### 🐞 Hata Düzeltme Raporu (Bug Fixes)

#### 1. [KRİTİK] Eksik Bileşen Nedeniyle Sahnede Artık Nesne Sızıntısı (Dangling Object Leak)
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/Factory.cs`](Assets/Scripts/Game/Factory.cs)
* **Hata Tanımı:** `Object.Instantiate(prefab)` çağrıldıktan sonra `instance.GetComponent<T>()` değeri `null` döndüğünde (örneğin kule prefabında yanlışlıkla `Tower` script'i unutulmuşsa), `instance` sahnede yok edilmeden başıboş kalıyor ve bellek sızıntısına yol açıyordu.
* **Çözüm:** `ValidateAndGetComponent(...)` metodu eklendi. Bileşenin bulunamadığı tespit edilirse detaylı hata logu basılır ve sahnede oluşan artık GameObject `Object.Destroy` ile anında temizlenir.
* **Önlenen Sorun:** Hiyerarşide biriken görünmez/bozuk GameObject'lerin performans düşüşü yaratması ve null referans zincirleri engellendi.

#### 2. [KRİTİK] Eşzamanlı Coroutine Çakışması ve İndeks Bozulması (Race Condition)
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
* **Hata Tanımı:** `StartSequentialTowerSpawn` veya `StartSequentialEnemySpawn` art arda birden fazla kez tetiklendiğinde önceki Coroutine durdurulmuyordu. Birden fazla Coroutine aynı anda çalışarak `_currentTowerIndex` ve `_currentEnemyIndex` sayaçlarını bozuyor ve çift üretim yapıyordu.
* **Çözüm:**
  * `_towerSpawnCoroutine` ve `_enemySpawnCoroutine` handle referansları eklendi.
  * Yeni bir sıralı üretim başlatılmadan önce çalışmakta olan Coroutine `StopSequentialTowerSpawn()` / `StopSequentialEnemySpawn()` ile güvenli bir şekilde sonlandırıldı.
  * `OnDisable()` içerisinde `StopAllSpawning()` çağrısı konularak sahne geçişlerinde Coroutine sızıntısı engellendi.
* **Önlenen Sorun:** Dalga sistemlerinde düşmanların üst üste veya kural dışı hızda spawn olması önlendi.

#### 3. [MANTIK HATASI] Dalga Gecikmesi Hesaplama Kayması (Cumulative Delay Glitch)
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
* **Hata Tanımı:** `CreateEnemiesSequentiallyCoroutine` içerisindeki `spawnData.SpawnDelay - lastDelay` işlemi, negatif değerler veya sırasız dalga süreleri geldiğinde yanlış bekleme süreleri üretiyordu.
* **Çözüm:** `waitTime = Mathf.Max(0f, targetDelay - previousDelay)` ile negatif zamanlama engellendi ve dalga zamanı delta hesabı sağlamlaştırıldı.
* **Önlenen Sorun:** Düşman dalgalarının beklenmeyen anlarda topluca veya gecikmeli çıkması sorunu giderildi.

#### 4. [BELLEK / REFERANS] Yok Edilen Nesnelerin Listede 'Hayalet Referans' Olarak Kalması
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/GameFactory.cs`](Assets/Scripts/Game/GameFactory.cs)
* **Hata Tanımı:** Sahnede öldürülen düşmanlar veya birleştirilen kuleler yok edildiğinde (Destroy), fabrikanın takip listelerinde (`_createdTowers`, `_createdEnemies`) Unity'nin null wrapper referansları kalıyor ve indeksle çağırmalarda `MissingReferenceException` riski doğuyordu.
* **Çözüm:**
  * `CleanupDestroyedObjects()` metodu eklendi.
  * Tüm getter ve sorgu metotlarına null kontrolü (`tower != null && tower.gameObject != null`) entegre edildi.
  * `RemoveTower` ve `RemoveEnemy` metotları oluşturuldu.
* **Önlenen Sorun:** Ölmüş düşmanlara veya satılmış kulelere ateş etmeye çalışma veya erişme kaynaklı oyun çökmeleri engellendi.

#### 5. [PERFORMANS] Kule Üretiminde Gereksiz Component Sorgusu
* **Tarih & Saat:** 2026-10-24 17:56:10
* **İlgili Dosya:** [`Assets/Scripts/Game/GameFactory.cs`](Assets/Scripts/Game/GameFactory.cs)
* **Hata Tanımı:** `tower.GetComponent<RectTransform>()` çağrısı her kule üretildiğinde tip sorgulama yükü oluşturuyordu.
* **Çözüm:** `if (tower.transform is RectTransform rect)` hızlı pointer type check yapısına dönüştürüldü.
* **Önlenen Sorun:** Bellek alokasyonu ve CPU döngüleri optimize edildi.

---

## 📅 [2026-10-24 18:05:00] — IGameFactory Erişilememe ve Meta/Proje Entegrasyon Düzeltmesi

### 🐞 Hata Düzeltme Raporu (Bug Fixes)

#### 6. [DERLEME / ASSET PIPELINE] `IGameFactory` Meta Dosyası Eksikliği ve IDE Tanınmama Sorunu
* **Tarih & Saat:** 2026-10-24 18:05:00
* **İlgili Dosyalar:** [`Assets/Scripts/Game/IGameFactory.cs`](Assets/Scripts/Game/IGameFactory.cs), [`Assets/Scripts/Game/IGameFactory.cs.meta`](Assets/Scripts/Game/IGameFactory.cs.meta), [`Assembly-CSharp.csproj`](Assembly-CSharp.csproj), [`Assembly-CSharp.Player.csproj`](Assembly-CSharp.Player.csproj), [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
* **Hata Tanımı:** `IGameFactory.cs` dosyası oluşturulurken Unity'nin zorunlu `.meta` dosyasının oluşmaması sebebiyle Unity derleyicisi dosyayı derleme pipeline'ına dahil etmiyordu. Bu nedenle `GameFactory.cs` ve `GameManager.cs` üzerinde `error CS0246: The type or namespace name 'IGameFactory' could not be found` derleme ve IDE erişim hatası alınıyordu.
* **Çözüm:**
  1. `Assets/Scripts/Game/IGameFactory.cs.meta` dosyası oluşturuldu.
  2. `Assembly-CSharp.csproj` ve `Assembly-CSharp.Player.csproj` proje dosyalarına `Assets/Scripts/Game/IGameFactory.cs` derleme tanımı eklendi.
  3. `GameManager` üzerindeki `GameFactory` özelliği hem somut `GameFactory` hem de `IGameFactory` (ek `Factory` özelliği ile) uyumlu hale getirildi.
* **Önlenen Sorun:** IDE ve Unity konsolundaki derleme hatası (`CS0246`) tamamen giderildi.

---

## 📅 [2026-10-25 15:37:00] — TowerData ve EnemyData Veri Modellerinin Genişletilmesi

### 🛠️ Geliştirme Raporu (Improvements)

#### 5. `TowerData` ve `EnemyData` İçin Yeni Savaş, Şarjör, Mermi ve Ekonomi Parametreleri
* **Tarih & Saat:** 2026-10-25 15:37:00
* **İlgili Dosyalar:** [`Assets/Scripts/Game/Data/TowerData.cs`](Assets/Scripts/Game/Data/TowerData.cs), [`Assets/Scripts/Game/Data/EnemyData.cs`](Assets/Scripts/Game/Data/EnemyData.cs)
* **Kategori:** Veri Mimarisi & Oynanış (Gameplay)
* **Açıklama:**
  * Mevcut olan özellikler korunup (`BaseData`: `id`, `entityName`, `maxHealth`, `currentHealth`; `damage`, `attackRange`, `moveSpeed`), eksik olan tüm alanlar eklendi:
  * **`TowerData` Eklenen Özellikler:**
    * `tier`: Merge seviyesi (1-10)
    * `icon`: 2D arayüz/grid ikonu
    * `armor`: Hasar azaltma / dayanıklılık
    * `fireRate`: Atış hızı / iki mermi arası süre (eski `AttackSpeed` geriye dönük uyumlulukla bu alana bağlandı)
    * `missChance`: Iskalama yüzdesi (%0 - %100)
    * `magazineCapacity`: Şarjördeki mermi kapasitesi
    * `reloadDuration`: Şarjör doldurma süresi (sn)
    * `projectilePrefab`: Ateşlenen mermi/roket objesi
    * `projectileSpeed`: Mermi hareket hızı
    * `TowerName`: `BaseData.EntityName` ile senkronize erişim özelliği
  * **`EnemyData` Eklenen Özellikler:**
    * `armor`: Zırh / hasar kırma miktarı
    * `blockChance`: Savunma / bloklama şansı (%0 - %100)
    * `attackRange`: Kuleye yaklaşınca durup saldıracağı menzil
    * `fireRate`: Saldırı/atış sıklığı
    * `magazineCapacity`: Şarjör kapasitesi
    * `reloadDuration`: Silah dolum süresi (sn)
    * `goldReward`: Öldüğünde kazandıracağı altın miktarı
    * `scoreReward`: Öldüğünde kazandıracağı skor puanı
    * `EnemyName`: `BaseData.EntityName` ile senkronize erişim özelliği
  * **Yapılan Sadeleştirme:** `prefab` özelliği doğrudan veri modellerinden kaldırılarak sorumluluğun `TowerSpawnData` ve `EnemySpawnData` üzerinde kalması sağlandı.
* **Sağlanan Fayda:** Kule ve düşmanların şarjör, reload, mermi hızı, bloklama ve ödül mekanikleri gibi gelişmiş shooter/tower defense dinamikleri tam olarak veri tabanına entegre edildi; hiçbir mevcut veri veya script referansı bozulmadı.

---

### ⚖️ [GELİŞTİRME]: Kule & Düşman ScriptableObject Veri Dengesi (Balance) ve Rehberi
* **Tarih & Saat:** 2026-10-25 15:47:00
* **İlgili Dosyalar:**
  * [`TowerDataSO.asset`](Assets/Resources/ScriptableObjects/TowerDataSO.asset)
  * [`TowerData_01.asset ... TowerData_10.asset`](Assets/Resources/ScriptableObjects/Towers/)
  * [`EnemyDataSO.asset`](Assets/Resources/ScriptableObjects/EnemyDataSO.asset)
  * [`EnemyData_01.asset ... EnemyData_10.asset`](Assets/Resources/ScriptableObjects/Enemies/)
  * [`BALANCE_README.md`](BALANCE_README.md)
  * [`README.md`](README.md)
* **Açıklama / İhtiyaç:** 10 seviyeli kule ve düşman verilerinin merge oyunu mantığına uygun, kademeli, dengeli ve tatmin edici bir ilerleme eğrisine kavuşturulması; oyuncuya birleştirme (merge) teşviki sağlayacak matematiksel DPS ve TTK (Time-To-Kill) oranlarının kurulması ve sistemin şeffaf bir dokümantasyonla kayıt altına alınması.
* **Uygulanan Çözüm / Yenilik:**
  * **Kule Dengeleme Eğrisi (1-10 Tier):**
    * İki kule birleştirildiğinde (`2 x Tier N < 1 x Tier N+1`) sürdürülebilir DPS değeri yaklaşık %5 - %15 daha karlı olacak şekilde kurgulandı.
    * Tier 1'den Tier 10'a doğru: Can 100 -> 1800, Hasar 12 -> 1380, Atış Hızı 1.0 -> 3.5, Menzil 3.0m -> 6.8m, Şarjör 8 -> 40 mermi, Mermi Hızı 10 -> 42 m/s artırıldı.
    * Iskalama şansı %15'ten %0'a düşürüldü; şarjör doldurma süresi 2.2 saniyeden 0.8 saniyeye indirildi.
  * **Düşman Dengeleme Eğrisi (1-10 Seviye):**
    * Farklı düşman rolleri tanımlandı: Hızlı Koşucular (*Goblin Runner, Shadow Stalker*), Ağır Zırhlı Tanklar (*Stone Golem, Ogre Tyrant*), Standart Savaşçılar (*Orc Warrior, Troll Brute*) ve Epik Boss (*Dragon Overlord*).
    * Can havuzu 60 HP'den 2400 HP'ye, Zırh 0'dan 40'a, Blok şansı %0'dan %20'ye kadar dengelendi.
    * Öldürme ödülleri 10 - 500 Altın ve 50 - 3000 Skor puanı olarak katlanarak ölçeklendi.
  * **Tüm Unity Asset'leri Güncellendi:** 10 kule ve 10 düşman `.asset` dosyası ile varsayılan şablonlar bu değerlerle yenilendi.
  * **Eksiksiz ve Basit Dokümantasyon (`BALANCE_README.md`):** Tüm istatistik tabloları, savaş formülleri (net hasar, bloklama, efektik DPS) ve TTK örnekleri hazırlanarak projeye eklendi.
* **Sonuç & Sağlanan Fayda:** Oyunun seviye ilerleyişi matematiksel olarak sağlam bir temele oturtuldu, merge mekaniği anlamlı ve teşvik edici kılındı.

---

### 🐞 [BUG FIX]: VS Code YAML Eklentisi Unity Custom Tag ("Unresolved tag: tag:unity3d.com,2011:114") Uyarısı Çözümü
* **Tarih & Saat:** 2026-10-25 15:52:00
* **İlgili Dosyalar:** [`.vscode/settings.json`](.vscode/settings.json)
* **Açıklama / Hata Tanımı:** Unity'nin ScriptableObject, Prefab ve Scene dosyalarındaki zorunlu `%TAG !u! tag:unity3d.com,2011:` ve `--- !u!114 &11400000` başlıkları nedeniyle, VS Code içerisindeki YAML doğrulayıcısı `Unresolved tag: tag:unity3d.com,2011:114` uyarısı/hatası veriyordu.
* **Uygulanan Çözüm / Yenilik:**
  * `.asset` ve diğer Unity dosyalarının yapısı bozulmadan korundu (Unity deserializer için bu başlık zorunludur).
  * `.vscode/settings.json` konfigürasyonuna Unity'nin sık kullanılan Type ID'leri (`tag:unity3d.com,2011:114 mapping`, `!u!114 mapping` vb.) `yaml.customTags` olarak tanıtıldı.
  * `files.associations` alanındaki geçersiz trailing comma düzeltilerek JSON formatı standart hale getirildi.
* **Sonuç & Sağlanan Fayda:** Unity asset dosyalarında hiçbir değişiklik yapılmadan ve Unity'nin okuma formatı riske atılmadan IDE üzerindeki tüm `Unresolved tag` hataları temizlendi.

---

### 🛠️ [GELİŞTİRME]: Tower Modüler Kontrolcüleri ve TowerUpgradeData Sistemi
* **Tarih & Saat:** 2026-10-28 02:08:00
* **İlgili Dosyalar:**
  * [`TowerHealthController.cs`](Assets/Scripts/Game/TowerHealthController.cs)
  * [`TowerCombatController.cs`](Assets/Scripts/Game/TowerCombatController.cs)
  * [`TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs)
  * [`TowerUpgradeController.cs`](Assets/Scripts/Game/TowerUpgradeController.cs)
  * [`TowerUpgradeData.cs`](Assets/Scripts/Game/Data/TowerUpgradeData.cs)
  * [`TowerData.cs`](Assets/Scripts/Game/Data/TowerData.cs)
  * [`Tower.cs`](Assets/Scripts/Game/Tower.cs)
* **Açıklama / İhtiyaç:** Kule biriminin Tek Sorumluluk Prensibi'ne (SRP) uygun olarak can/dayanıklılık, hedef bulma ve atış, grid sürükle-bırak/merge ve seviye yükseltme (upgrade) davranışlarının ayrı kontrolcülere bölünmesi; kulelerin kaç level upgrade alabileceğini ve hangi level'ların upgrade alıp almayacağını belirleyen esnek bir ScriptableObject veri modelinin kurulması.
* **Uygulanan Çözüm / Yenilik:**
  * **`TowerHealthController`:** Kulenin can (`CurrentHealth`, `MaxHealth`) ve zırh (`Armor`) mantığını üstlendi. Zırh indirgemeli net hasar hesabı, iyileşme ve can/ölüm eventleri (`OnHealthChanged`, `OnDamageTaken`, `OnDeath`) eklendi.
  * **`TowerCombatController`:** Menzil içi en yakın hedef tespiti, `FireRate` zamanlaması, `MagazineCapacity` ve `ReloadDuration` bekleme süreci, `MissChance` ıskalama kontrolü ve mermi fırlatma/hitscan hasar yönetimi kuruldu.
  * **`TowerMovementController`:** Merge-Shooter oyun dinamiğine uygun grid sürükle-bırak (Drag & Drop), geçerli slota yerleşme, boş/dolu slot algılama, aynı seviyedeki kuleyle birleşme (`OnMergeTriggered`) ve geçersiz alanda eski slota geri dönme (Snap-back) sistemi geliştirildi.
  * **`TowerUpgradeController`:** Seviye atlama kontrolü, `CanUpgrade()`, `IsLevelUpgradable()`, bir sonraki geçerli upgrade seviyesini bulma ve seviye başı stat bonuslarını can/saldırı sistemlerine uygulama mantığı yazıldı.
  * **`TowerUpgradeData` & `TowerUpgradeLevelConfig`:** `ScriptableObject` tabanlı yükseltme mimarisi oluşturuldu; maksimum upgrade seviyesi (`maxUpgradeLevel`), seviye başı aktiflik kontrolü (`isUpgradeAvailable` - upgrade almayan seviyeleri belirleme), maliyet ve stat artışları modellendi. `TowerData` içine `upgradeData` referansı eklendi.
  * **`Tower` (Facade):** 4 kontrolcüyü `RequireComponent` ile güvenceye alarak merkezi bir koordinatör haline getirildi.
* **Sonuç & Sağlanan Fayda:** Kule sistemi monolitik yapıdan çıkarılarak tamamen modüler, test edilebilir ve genişletilebilir bir mimariye kavuşturuldu; Unity meta ve csproj kayıtları eksiksiz sağlandı.

---

### 🛠️ [GELİŞTİRME]: Tower Prefab'lerine Tower Sistem Bileşenlerinin Enjeksiyonu
* **Tarih & Saat:** 2026-10-28 11:04:00
* **İlgili Dosyalar:**
  * [`Assets/Resources/Prefabs/Towers/Tower1_Prefab.prefab ... Tower10_Prefab.prefab`](Assets/Resources/Prefabs/Towers/)
* **Açıklama / İhtiyaç:** `Assets/Resources/Prefabs/Towers` klasöründeki kule prefab objelerinde yalnızca UI görsel bileşenleri (`Image`, `CanvasRenderer`, `BoxCollider2D`) bulunuyordu. Kulelerin oyunda aktif çalışabilmesi için yeni geliştirilen tüm Tower sistemi bileşenlerinin prefab'lere eklenmesi gerekiyordu.
* **Uygulanan Çözüm / Yenilik:**
  * 10 adet kule prefabının tamamına (`Tower1_Prefab` - `Tower10_Prefab`) aşağıdaki bileşenler Unity YAML serileştirme standardına uygun biçimde enjekte edildi:
    * `Tower` (Merkezi Yönetim / Facade)
    * `TowerHealthController` (Can, Zırh ve Hasar Kontrolü)
    * `TowerCombatController` (Menzil, Hedefleme, Atış ve Reload Kontrolü)
    * `TowerMovementController` (Drag & Drop, Grid Slot Yerleşimi ve Merge Kontrolü)
    * `TowerUpgradeController` (Seviye Yükseltme ve Stat Bonus Kontrolü)
  * GameObject bileşen hiyerarşisi (`m_Component`) ve bileşenler arası karşılıklı referans bağları (`tower`, `healthController`, `combatController`, `movementController`, `upgradeController`) eksiksiz kuruldu.
* **Sonuç & Sağlanan Fayda:** Tüm kule prefabları runtime'da spawn edildiğinde ekstra bileşen ekleme veya başlatma zahmeti olmadan doğrudan çalışır hale getirildi.

---

### 🎮 [GELİŞTİRME & ENTEGRASYON]: Tower Test Ortamının Hazırlanması ve Merge Entegrasyonu
* **Tarih & Saat:** 2026-10-28 11:13:00
* **İlgili Dosyalar:**
  * [`Trail.unity`](Assets/Scenes/Trail.unity)
  * [`GameplayData.asset`](Assets/Resources/ScriptableObjects/GameplayData.asset)
  * [`GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs)
  * [`Tower.cs`](Assets/Scripts/Game/Tower.cs)
* **Açıklama / İhtiyaç:** Yeni bileşenleri eklenen 10 adet Tower prefabının sahnede anında test edilebilmesi için sahne, veri şablonu ve birleştirme (merge) akışının eksiksiz birbirine bağlanması.
* **Uygulanan Çözüm / Yenilik:**
  * **Sahne Hazırlığı (`Trail.unity`):** Sahnede `GameManager.towerPrefab` referansına `Tower1_Prefab` atandı. Test ekranının doğrudan açılabilmesi için `Sign-In_Window` pasife alınıp `Gameplay` ekranı ve `MergeGrid` doğrudan etkileşime hazır hale getirildi.
  * **Veri Bağlantısı (`GameplayData.asset`):** 10 adet kule seviyesine karşılık gelen `Tower1_Prefab` ... `Tower10_Prefab` referansları ve `defaultTowerPrefab` atandı.
  * **UI Canvas Desteği (`TowerMovementController.cs`):** Canvas tabanlı grid sistemi için Unity `EventSystems` (`IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`, `IPointerDownHandler`) arayüzleri entegre edildi. Slot ve Tower tespitine `EventSystem.RaycastAll` desteği eklendi.
  * **Merge Sistemi Entegrasyonu (`GameManager.MergeTowers`):** Aynı seviyedeki kuleler birbirinin üzerine sürüklendiğinde eski kuleleri silip hedef slotta bir sonraki `Tier` (örn: Lv.1 + Lv.1 = Lv.2) kulesini otomatik oluşturan fonksiyon yazıldı.
* **Sonuç & Sağlanan Fayda:** Unity Editor'de `Play` tuşuna basıldığı anda kuleler sahnede spawn olur; grid slotları arasında sürüklenebilir, aynı seviyedeki kuleler birleştirilebilir (merge edilebilir) ve kuleler menzile giren hedeflere otomatik ateş açabilir duruma getirildi.

---

### 🐞 [BUG FIX & GELİŞTİRME]: Tower UI Derinlik Sırası (Sorting Order), Mask Kırpılması ve Grid Slot Hareket Sorunlarının Giderilmesi
* **Tarih & Saat:** 2026-10-28 11:42:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
* **Hata Tanımı & İhtiyaç:**
  1. Kuleler grid üzerinde sürüklenirken veya taşınırken slot görsellerinin (`Slot_0`), diğer satırların (`Row`) ve arka plan UI panellerinin arkasında kalıyordu.
  2. `MergeGrid` içerisindeki `Viewport` objesinde bulunan `Mask` bileşeni nedeniyle kule sınırın dışına sürüklendiğinde kırpılıyor (clip/hide) veya kayboluyordu.
  3. `NavigationScreenCanvas` (`SortingOrder: 2`) `GameplayCanvas`'ın (`SortingOrder: 0`) önünde çizildiği için kuleler alt menülerin arkasında kalıyordu.
  4. Sürüklenen kulenin kendi UI Image ve Collider2D bileşenleri raycast'i engellediği için `DetectTargetSlot` hedef slotu bulamıyor, kule kendi ebeveyn slotuna geri dönmeye zorlanıyor veya slotlar arası geçiş yapamıyordu.
  5. Dolu bir slota farklı seviyede bir kule bırakıldığında yer değiştirme (Swap) mekanizması bulunmadığından hareket başarısız oluyordu.
* **Uygulanan Çözüm / Yenilik:**
  * **Dinamik Drag Layer & Reparenting (`TowerMovementController`):** Sürükleme başladığında kule geçici olarak doğrudan kök Canvas'a (`_parentCanvas.transform`) taşınır ve `SetAsLastSibling()` ile en öne alınır. Böylece `Viewport`'un `Mask`'ından ve `HorizontalLayoutGroup`'tan kurtularak tüm UI elemanlarının üzerinde serbestçe gezer.
  * **Sorting Order Güvencesi:** Sürükleme esnasında kuleye eklenen `Canvas` bileşeninin `overrideSorting = true; sortingOrder = 1000;` değeri atanarak ekrandaki tüm canvas ve panellerin en üstünde çizilmesi sağlandı. Yerleştiğinde normale döner.
  * **Raycast Geçirgenliği (`CanvasGroup`):** Sürükleme anında `_canvasGroup.blocksRaycasts = false;` yapılarak imlecin altındaki hedef slot veya kulelerin engelsizce tespit edilmesi sağlandı. Sürükleme bittiğinde `blocksRaycasts = true;` yapılır.
  * **Mesafe Tabanlı Slot Yakalama (Distance Snapping Fallback):** Raycast'in kaçırıldığı durumlar için `FindNearestSlot` fonksiyonu geliştirildi. Kullanıcı slotun hafif yanına bıraksa dahi 160 piksel toleransla en yakın slota kusursuz yapışır (snap).
  * **Slot Takası (Swap) Desteği:** Farklı seviyedeki iki kule birbirinin üzerine sürüklendiğinde, her iki kulenin slotları karşılıklı yer değiştirir (Swap).
  * **Sahne Düzeltmeleri (`Trail.unity`):** `GameplayCanvas` sorting order değeri `10`'a yükseltildi, `MergeGrid -> Viewport` üzerindeki gereksiz `Mask` devre dışı bırakıldı.
* **Sonuç & Sağlanan Fayda:** Kuleler artık hiçbir UI panelinin veya slotun arkasında kalmaz, kırpılmaz; grid slotları arasında son derece akıcı, hassas ve pürüzsüz biçimde taşınabilir, yer değiştirilebilir ve birleştirilebilir (merge).

---

### 🛠️ [SAHNE DÜZELTME & AUDIT]: `Trail.unity` Sahne Bütünlüğü, Duplicate Singletons ve UI Çözünürlük Düzeltmeleri
* **Tarih & Saat:** 2026-10-28 11:53:00
* **İlgili Dosyalar:**
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
* **Hata Tanımı & İhtiyaç:**
  1. `Managers` GameObject'i içerisinde hem `SaveManager` hem de `AuthenticationManager` bulunurken, sahnede aynı zamanda bağımsız `SaveManager` ve `AuthenticationManager` GameObjects'leri de yer alıyordu. Bu durum `Awake()` esnasında singleton çakışmasına ve `Destroy(gameObject)` nedeniyle `Managers` nesnesinin imha olmasına yol açıyordu.
  2. `AuthenticationController` GameObject'i üzerindeki script referansının `m_EditorClassIdentifier` değeri `AuthenticationController` olarak kalmıştı; oysa C# sınıfı `AuthenticationUIController` olarak adlandırılmıştı. Bu uyumsuzluk script yükleme uyarısına sebep oluyordu.
  3. `NavigationScreenCanvas`'ın `CanvasScaler` referans çözünürlüğü `{x: 1920, y: 1080}` (yatay) olarak tanımlıydı; oysa oyun `GameplayCanvas` ve `LandingScreenCanvas`'ta `{x: 1080, y: 1920}` (dikey) oran kullanıyordu. Bu oran uyumsuzluğu pencerelerin hatalı ölçeklenmesine yol açıyordu.
  4. `MergeGrid -> Viewport`'un `Mask` bileşeni kuleleri sınır dışına çıkıldığında maskeleyip gizliyordu.
* **Uygulanan Çözüm / Yenilik:**
  * **Duplicate Singleton Çözümü:** `Managers` nesnesi (`m_IsActive: 0`) pasife alınarak sahnede tekil kalan bağımsız `SaveManager` ve `AuthenticationManager` nesnelerinin çakışmasız, temiz başlaması sağlandı.
  * **Script Identifier Eşitlemesi:** MonoBehaviour 471361927 bileşeni `Assembly-CSharp::Authentication.UI.AuthenticationUIController` ile tam eşleştirildi.
  * **CanvasScaler Standardizasyonu:** `NavigationScreenCanvas` referans çözünürlüğü `{x: 1080, y: 1920}` olarak düzeltildi.
  * **Maske & Sorting Güvencesi:** `GameplayCanvas` sorting order 10'da tutuldu, Viewport üzerindeki Mask devredışı bırakılarak hiyerarşi bütünlüğü korundu.
* **Sonuç & Sağlanan Fayda:** Sahne açılışında oluşan singleton çakışmaları, çözünürlük tutarsızlıkları ve script yükleme uyarıları sistemi bozmadan tamamen giderildi; sahne 555 YAML bloğuyla %100 doğrulanmış duruma getirildi.

---

### 🐞 [BUG FIX & REFACTOR]: Gridler Arası Geçiş (MergeGrid <-> ActiveTowersBG), Çift Yönlü Hareket ve Kesin Yapışma (Snapping) Çözümü
* **Tarih & Saat:** 2026-10-28 12:04:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs)
  * [`Assets/Scripts/Game/TowerCombatController.cs`](Assets/Scripts/Game/TowerCombatController.cs)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
* **Hata Tanımı & Kök Neden:**
  1. Kule bir kez başka bir gride/slota taşındıktan sonra (`Tower` üzerine dinamik eklenen `Canvas` bileşeni nedeniyle) `GetComponentInParent<Canvas>()` kendi Canvas'ını buluyor ve kuleyi kendisine ebeveynlemeye çalışarak (`Cannot parent to self`) ikinci sürüklemeyi kilitliyordu ("gittiği gridden eski gride gidemiyor").
  2. Hedef slot tespiti yalnızca imleç ofsetine baktığı için, kuleyi kenarından tutan kullanıcılarda imleç slotun dışına düşüyor ve en yakın slot yakalanamayarak kule eski yerine dönüyordu ("yapışmada sorun oluşuyor").
  3. `MergeGrid` üzerindeki `ScrollRect` bileşeni sürükleme olaylarını (`OnBeginDrag`) kısmen yutabiliyordu.
  4. Float mesafe toleransı ve sonsuz Lerp döngüsü yerine garantili bir süre sonlandırması yoktu.
* **Uygulanan Çözüm / Yenilik:**
  * **Nested Canvas Kaldırıldı & `DragLayer` Mimarisi:** Kule üzerindeki geçici alt Canvas/GraphicRaycaster yapısı tamamen kaldırılarak `GameplayCanvas` kökünde tekil bir `DragLayer` konteyneri oluşturuldu. Kule sürüklenirken buraya alınır, bırakıldığında slota geçer. İkinci veya bininci sürükleme fark etmeksizin hiçbir durum kilitlenmesi yaşanmaz.
  * **Çift Referanslı Slot Yakalama (`FindBestSlot`):** Slot arama fonksiyonu hem kulenin görsel merkezi (`transform.position`) hem de işaretçi (`pointerPos`) konumunu birlikte değerlendirir; 220px geniş toleransla en yakın slotu kesin olarak bulur.
  * **İki Yönlü Çift Grid Desteği:** `MergeGrid` (12 slot) ile `ActiveTowersBG` (6 slot) arasında tam geçiş sağlandı. Kuleler iki grid arasında serbestçe taşınabilir, yer değiştirebilir (swap) ve birleşebilir (merge).
  * **120ms Ease-Out Sinüs Coroutine:** Kule slota bırakıldığında sonsuz Update lerp'i yerine 120ms'lik matematiksel bir Ease-Out eğrisiyle slotun tam merkezine (`anchoredPosition = Vector2.zero`) kayarak pürüzsüzce oturur (snap).
  * **`ScrollRect` Müdahalesi Engellendi:** `MergeGrid`'deki statik ScrollRect bileşeni devre dışı bırakıldı.
  * **Sürükleme Sırasında Ateş Etme Durduruldu:** `TowerCombatController`, kule sürüklenirken (`IsDragging`) atış yapmayı geçici olarak durdurur.
* **Sonuç & Sağlanan Fayda:** Kuleler artık hem kendi gridi içinde hem de `MergeGrid` ile `ActiveTowersBG` arasında dilediğiniz kadar ileri-geri taşınabilir, asla kilitlenmez ve slot merkezine anında, pürüzsüzce yapışır.

---

### 🐞 [BUG FIX & YAPILANDIRMA]: Trail.unity YAML Etiket (Custom Tag) ve Duplicate Map Key Linter Hatalarının Çözümü
* **Tarih & Saat:** 2026-10-28 12:18:00
* **İlgili Dosyalar:**
  * [`.vscode/settings.json`](.vscode/settings.json)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
* **Hata Tanımı & Kök Neden:**
  1. `Unresolved tag: tag:unity3d.com,2011:29` (Satır 3 - OcclusionCullingSettings)
  2. `Unresolved tag: tag:unity3d.com,2011:104` (Satır 13 - RenderSettings)
  3. `Unresolved tag: tag:unity3d.com,2011:157` (Satır 42 - LightmapSettings)
  4. `Unresolved tag: tag:unity3d.com,2011:196` (Satır 98 - NavMeshSettings)
  5. `Unresolved tag: tag:unity3d.com,2011:108` (Satır 7663 - Light)
  6. `Unresolved tag: tag:unity3d.com,2011:1660057539` (Satır 11171 - SceneRoots)
  7. `Map keys must be unique` (Satır 1315)
  * **Kök Neden:** VS Code YAML eklentisi (`redhat.vscode-yaml`), `.vscode/settings.json` içerisindeki `yaml.customTags` listesinde Unity'ye özgü etiket tanımları eksik olduğunda bu etiketleri çözümleyemez. Ayrıca ara dökümanlardaki (`!u!222`, `!u!224` vb.) kısa etiket tanımları eksik olduğunda ayrıştırıcı (parser) döküman sınırlarını ayırt edemeyip iki farklı MonoBehaviour bloğundaki `m_EditorHideFlags` anahtarını aynı harita bağlamında algılayarak satır 1315'te sahte "Map keys must be unique" hatası veriyordu.
* **Uygulanan Çözüm / Yenilik:**
  * Projedeki tüm sahneler, prefablar ve asset dosyaları taranarak kullanılan tüm Unity ClassID'leri (`29`, `60`, `61`, `104`, `108`, `157`, `196`, `222`, `224`, `1660057539` vb.) eksiksiz çıkarıldı.
  * `.vscode/settings.json` içerisindeki `yaml.customTags` yapılandırmasına hem tam URI biçimi (`tag:unity3d.com,2011:<id> mapping`) hem de kısa etiket biçimi (`!u!<id> mapping`) olacak şekilde 70 adet kural eklendi.
  * `Trail.unity` sahne dosyasının 555 döküman bloğu Python ile sözdizimi ve anahtar tekilliği açısından tam olarak doğrulandı; sıfır sözdizimi hatası teyit edildi.
* **Sonuç & Sağlanan Fayda:** VS Code içerisindeki 6 "Unresolved tag" uyarısı ve 1 "Map keys must be unique" hatası oyun kodlarına ve sahne mantığına hiçbir zarar vermeden kalıcı olarak giderildi.

---

### 🐞 [BUG FIX]: Tower.cs 'CS1739: SetCurrentSlot does not have a parameter named snapImmediate' Derleme Hatasının Giderilmesi
* **Tarih & Saat:** 2026-10-28 12:22:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/Tower.cs`](Assets/Scripts/Game/Tower.cs)
  * [`Assets/Scripts/Game/TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs)
* **Hata Tanımı & Kök Neden:**
  * `Tower.cs` 76. satırında `movementController.SetCurrentSlot(transform.parent, snapImmediate: true);` çağrısı yapılıyordu.
  * Ancak `TowerMovementController.SetCurrentSlot` metodunun imzası `(Transform slot, bool animate = true)` olarak güncellendiği için Roslyn derleyicisi `CS1739: The best overload for 'SetCurrentSlot' does not have a parameter named 'snapImmediate'` hatası veriyordu.
* **Uygulanan Çözüm / Yenilik:**
  * [`Tower.cs`](Assets/Scripts/Game/Tower.cs) içerisindeki çağrı, kule açılışında animasyonsuz olarak doğrudan yerine oturması için kanonik `movementController.SetCurrentSlot(transform.parent, animate: false);` olarak güncellendi.
  * [`TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs) içerisindeki `SetCurrentSlot` metoduna tam geriye dönük uyumluluk (backward compatibility) kazandırılarak `(Transform slot, bool animate = true, bool snapImmediate = false)` imzası sağlandı. `snapImmediate: true` ile yapılan çağrılar otomatik olarak `animate = false` olarak ele alınır.
* **Sonuç & Sağlanan Fayda:** CS1739 derleme hatası kesin bir şekilde çözüldü, tüm controller metot çağrıları %100 uyumlu hale getirildi.

---

---

### 🛠️ [GELİŞTİRME]: Enemy Modüler Kontrolcü Mimarisi, Can Barı, Ölüm FX ve Prefab Entegrasyonu
* **Tarih & Saat:** 2026-11-03 21:58:00 (GMT+3)
* **İlgili Dosyalar:**
  * [Assets/Scripts/Game/Enemy.cs](Assets/Scripts/Game/Enemy.cs)
  * [Assets/Scripts/Game/EnemyHealthController.cs](Assets/Scripts/Game/EnemyHealthController.cs)
  * [Assets/Scripts/Game/EnemyMovementController.cs](Assets/Scripts/Game/EnemyMovementController.cs)
  * [Assets/Scripts/Game/EnemyCombatController.cs](Assets/Scripts/Game/EnemyCombatController.cs)
  * [Assets/Scripts/Game/EnemyVisualController.cs](Assets/Scripts/Game/EnemyVisualController.cs)
  * [Assets/Scripts/Game/TowerCombatController.cs](Assets/Scripts/Game/TowerCombatController.cs)
  * [Assets/Resources/Prefabs/Monsters/Monster01_Prefab.prefab ... Monster10_Prefab.prefab](Assets/Resources/Prefabs/Monsters/)
* **Açıklama / İhtiyaç:** Kule sisteminde başarıyla uygulanan Modüler Mimari ve Facade tasarım deseninin (SRP) düşman sistemine de kazandırılması; düşmanların zırh ve bloklama hesapları ile hasar alması, kule hattına yürümesi/durması, kulelere saldırması, başlarının üzerinde dinamik can barı (Health Bar) gösterilmesi, hasar flaşı ve öldüklerinde 20 karelik patlama efektinin (Death FX) oynatılması.
* **Uygulanan Çözüm / Yenilik:**
  * **EnemyHealthController:** Can (CurrentHealth, MaxHealth), zırh (Armor), savuşturma (BlockChance) yönetimi kuruldu. Bloklama (% kaçınma) ve zırh indirgemeli net hasar hesabı (Max(1, rawDamage - armor)), can/ölüm eventleri (OnHealthChanged, OnDamageTaken, OnDamageBlocked, OnDeath) eklendi.
  * **EnemyMovementController:** Düşmanın kule hattına doğru yürümesi (MoveSpeed), menzile girdiğinde durması (AttackRange), geçici yavaşlatma (ApplySlow) ve hareket eventleri kodlandı.
  * **EnemyCombatController:** Menzildeki kuleleri tespit etme (FindClosestTower), FireRate sıklığıyla kulelere hasar verme, şarjör (MagazineCapacity) ve mermi dolum süreci (ReloadDuration) geliştirildi.
  * **EnemyVisualController:** Düşman başının üstünde dinamik can barı oluşturma (enemy hp bar bg/fg), hasar anında kırmızı/beyaz parıldama (Damage Flash) ve ölüm anında 20 karelik EnemyDieFx Sprite animasyonunu oynatıp ödülleri (GoldReward, ScoreReward) işleme sistemi yazıldı.
  * **Enemy (Facade):** 4 kontrolcüyü RequireComponent ile bağlayarak merkezi koordinasyon sağlandı.
  * **TowerCombatController Entegrasyonu:** Kulelerin atış hasarı enemy.HealthController.TakeDamage(damage) zincirine bağlanarak blok ve zırh hesapları tam olarak birleştirildi.
  * **10 Canavar Prefabına Enjeksiyon:** Monster01_Prefab ile Monster10_Prefab arasındaki tüm prefab'lere bileşenler ve referans bağları eksiksiz eklendi.
* **Sonuç & Sağlanan Fayda:** Düşman birimleri kuleler gibi tam modüler, test edilebilir ve zengin görsel efektlere (HP barı, hasar flaşı, ölüm animasyonu) sahip bağımsız aktörler haline getirildi.


---

### 🛠️ [GELİŞTİRME]: GameManager Üzerinde Düşman Oluşturma (CreateEnemy) Metodu ve Otomatik Çalıştırma
* **Tarih & Saat:** 2026-11-03 22:08:00 (GMT+3)
* **İlgili Dosyalar:**
  * [Assets/Scripts/Game/GameManager.cs](Assets/Scripts/Game/GameManager.cs)
  * [Assets/Scripts/Game/GameFactory.cs](Assets/Scripts/Game/GameFactory.cs)
  * [Assets/Scripts/Game/IGameFactory.cs](Assets/Scripts/Game/IGameFactory.cs)
  * [Assets/Resources/ScriptableObjects/GameplayData.asset](Assets/Resources/ScriptableObjects/GameplayData.asset)
  * [Assets/Scenes/Trail.unity](Assets/Scenes/Trail.unity)
* **Açıklama / İhtiyaç:** Kule oluşturmada kullanılan CreateTowerOnEmptySlot ve CreateAllTowersSequentially mimarisinin tam dengi olacak şekilde, düşmanların da tekli veya lane (hat) bazlı üretilebilmesi (CreateEnemy, CreateEnemyAtLane); prefab/veri atanmadığında Resources fallback zincirinin devreye girmesi, Canvas ebeveynleme desteği ve oyun başlangıcında (Start()) otomatik olarak düşman üretiminin tetiklenmesi.
* **Uygulanan Çözüm / Yenilik:**
  * **CreateEnemy(dataSO, spawnPosition, parent):** Kuledeki CreateTowerOnEmptySlot ile birebir aynı mantıkta düşman üreten, eksik verileri Resources.Load ile tamamlayan ve OnEnemySpawned olayını tetikleyen fonksiyon tanımlandı.
  * **CreateEnemyAtLane(laneIndex, dataSO):** 6 aktif kule sütununun (lane 0-5) X koordinatlarını ve üst spawn Y yüksekliğini hesaplayıp doğrudan o hatta düşman indiren metot eklendi.
  * **Otomatik Prefab & Canvas Çözümleme:** GetEnemyPrefab() null döndüğünde Resources içerisindeki Monster01_Prefab'ı otomatik bulur; GetEnemyParent() düşmanları UI Canvas hiyerarşisine (Gameplay -> EnemyContainer) bağlar.
  * **Start() Otomasyonu:** Oyun başlatıldığında hem SpawnFromGameplayData() dalga akışı hem de bağımsız modda CreateEnemy() otomatik olarak çalıştırıldı.
  * **Sahne & Asset Bağlantıları:** Trail.unity sahnesi ve GameplayData.asset üzerindeki boş enemyPrefab ve defaultEnemyPrefab referansları Monster01_Prefab ile bağlandı.
* **Sonuç & Sağlanan Fayda:** Kule üretimiyle %100 simetrik, güvenli, fallback korumalı ve başlangıçta otomatik çalışan düşman üretim mekanizması sağlandı.

---

### 🐞 [BUG FIX]: TowerBeamEffect LineRenderer Görünümünün 2. Görseldeki Gibi Akıcı Dikey Damla Mermilere Dönüştürülmesi
* **Tarih & Saat:** 2026-11-03 22:52:00 (GMT+3)
* **İlgili Dosyalar:**
  * [Assets/Scripts/Game/TowerBeamEffect.cs](Assets/Scripts/Game/TowerBeamEffect.cs)
  * [Assets/Shaders/BulletStream.shader](Assets/Shaders/BulletStream.shader)
  * [Assets/Materials/BulletStreamMaterial.mat](Assets/Materials/BulletStreamMaterial.mat)
  * [Assets/Resources/Prefabs/Towers/Tower1_Prefab.prefab ... Tower10_Prefab.prefab](Assets/Resources/Prefabs/Towers/)
* **Açıklama / Hata Tanımı:** 1. görselde görüldüğü üzere kulelerin nişan/ateş hattı (BeamEffect) onlarca yatay, basık çizgi (comb/accordion) şeklinde görünmekteydi. 2. görselde ise kule namlusundan yukarı doğru akan, aralarında düzenli boşluklar bulunan canlı neon yeşili dikey kapsül/damla (pill/droplet) mermiler hedeflenmekteydi.
* **Uygulanan Çözüm / Yenilik:**
  * **Shader UV Tiling & Saturation:** `BulletStream.shader` fragment katmanında hat genişliği boyunca (`i.texcoord.y`) `saturate()` uygulanarak dokunun yatay eksende yan yana birden fazla tekrarlanması (taraklaşma) kesin olarak engellendi. Hat uzunluğu (`i.texcoord.x`) ise `_Tiling` ve `_Time.y * _ScrollSpeed` ile yukarı doğru pürüzsüz akacak şekilde ayarlandı.
  * **Material mainTextureScale İzolasyonu:** `TowerBeamEffect.cs` içerisinde her kare `_materialInstance.mainTextureScale` değerinin `(1, tiling)` olarak atanması Unity LineRenderer C++ mesh üreticisinin vertex UV'lerini kirleterek genişlik ekseninde 7.5 kat basıklık ve onlarca çizgi oluşturduğu tespit edildi. `mainTextureScale` değeri `Vector2.one` olarak sabitlendi; hat uzunluğu tekrarı doğrudan `_Tiling` shader değişkenine devredildi.
  * **LineRenderer Mode & Spacing:** Tüm 10 kule prefabinde (`Tower1` - `Tower10`) LineRenderer `textureMode` parametresi `LineTextureMode.Stretch` (0) ve `textureScale` `Vector2.one` yapıldı. `bulletSpacing` mesafesi 2. görseldeki akıcı damla aralığı olan `75f` değerine getirildi.
* **Sonuç & Sağlanan Fayda:** 1. görseldeki basık, sıkışık yatay çizgiler tamamen temizlendi. Bütün kulelerin BeamEffect akışı 2. görseldeki gibi net, temiz kenarlı, canlı parlayan dikey oval damla mermiler haline getirildi.

---

### 🛠️ [GELİŞTİRME]: GameplayData TowerCount ve EnemyCount Değerlerinin Kesin Sınırlandırılması (0 İse Üretmeme)
* **Tarih & Saat:** 2026-11-03 22:54:00 (GMT+3)
* **İlgili Dosyalar:**
  * [Assets/Scripts/Game/Data/GameplayData.cs](Assets/Scripts/Game/Data/GameplayData.cs)
  * [Assets/Scripts/Game/GameManager.cs](Assets/Scripts/Game/GameManager.cs)
* **Açıklama / İhtiyaç:** GameplayData üzerinde `TowerCount` veya `EnemyCount` 0 olarak tanımlandığında, eski getter mantığındaki `towers.Count` ve `enemies.Count` fallback'inden dolayı liste elemanı kadar nesne üretiliyordu. Sayı 0 ise kesinlikle kule ve düşman üretilmemesi sağlandı.
* **Uygulanan Çözüm / Yenilik:**
  * **GameplayData:** `TowerCount` ve `EnemyCount` getter metotları doğrudan `Mathf.Max(0, towerCount)` ve `Mathf.Max(0, enemyCount)` dönecek şekilde güncellendi. `GetTowerSpawnData`, `GetEnemySpawnData`, `GetActiveTowers` ve `GetActiveEnemies` metotlarına sayı <= 0 ise `null` / boş liste dönme koruması eklendi.
  * **GameManager:** `SpawnFromGameplayData()` metodu kule üretimini `TowerCount > 0` ve düşman dalga üretimini `EnemyCount > 0` şartlarına bağladı. `CreateAllTowersSequentially`, `CreateAllEnemiesSequentially`, `StartSequentialTowerSpawn`, `StartSequentialEnemySpawn` ve ilgili Coroutine'lere sayı <= 0 durumunda erken çıkış (early exit) korumaları eklendi.
* **Sonuç & Sağlanan Fayda:** Kule ve düşman üretimleri tam olarak `GameplayData` içerisindeki `TowerCount` ve `EnemyCount` adetlerine tabi kılındı; değerleri 0 olduğunda sahneye hiçbir nesne eklenmemesi garanti edildi.

### 🛠️ & 🐞 [GELİŞTİRME & BUG FIX]: Koridor Bazlı Düşman Üretimi, Yol Bitimi Kule Saldırısı / Slot İmhası ve Işın Kesişim Hasar Mekaniği
* **Tarih & Saat:** 2026-11-04 01:10:00 (GMT+3)
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/Enemy.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Enemy.cs)
  * [`Assets/Scripts/Game/EnemyMovementController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/EnemyMovementController.cs)
  * [`Assets/Scripts/Game/EnemyCombatController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/EnemyCombatController.cs)
  * [`Assets/Scripts/Game/TowerCombatController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/TowerCombatController.cs)
  * [`Assets/Scripts/Game/TowerMovementController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/TowerMovementController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs)
* **Açıklama / İhtiyaç & Hata Tanımı:**
  1. Düşmanların sahnede rastgele boşlukta değil, seviyedeki `EnemyRoads` altındaki 6 koridor objesinin (`EnemyRoads_0` .. `EnemyRoads_5`) doğrudan alt objesi (child) olarak sistemli ve gerçekçi şekilde üretilmesi.
  2. Düşmanların yolun bitimine (`rect.yMin + stoppingDistance`) geldiğinde durması; koridorda kule varsa kuleye hasar vermesi ve kule hasar alma olayını tetiklemesi.
  3. Düşman yol bitimine geldiğinde o hatta kule yoksa, `ActiveTowersBG` içerisindeki ilgili aktif slotu (`ActiveSlot_X`) yok etmesi ve oyuncunun artık o slota kule koymasının kalıcı olarak engellenmesi.
  4. Kulenin nişan/ışın efektine (BeamEffect) düşman çarpmadığı/değmediği sürece leveldeki hiçbir düşmanın hasar almaması (360 derece küresel menzil hatasının kaldırılması).
  5. Kulenin nişan/ışın efektine düşman çarptığında/kesiştiğinde kule tarafından anında algılanması, ateş edilmesi ve yalnızca o düşmana hasar verilmesi.
* **Uygulanan Çözüm / Yenilik:**
  * **EnemyRoads Ebeveynleme & Koridor Takibi (`Enemy.cs`, `EnemyMovementController.cs`, `GameManager.cs`):** `GameManager` seviyedeki `EnemyRoads` (6 yol) ve `ActiveTowersBG` (6 slot) nesnelerini hiyerarşik sırayla eşleştirdi. `CreateEnemyAtLane` ile düşmanlar ilgili yolun en tepesinde (`rect.yMax`) o yolun doğrudan alt objesi olarak oluşturulur.
  * **Yol Bitimi Durma & Kule / Slot Çatışması (`EnemyCombatController.cs`, `EnemyMovementController.cs`):** Düşman yolun sonuna ulaştığında hareketi durdurur (`OnReachedTarget`). `HandleLaneDefenseEngagement` metodu koridorda canlı kule varsa kuleye periyodik hasar verir (`targetTower.HealthController.TakeDamage`); kule yoksa `GameManager.Instance.DestroyActiveSlot(lane)` tetiklenerek o hattaki `ActiveSlot` tamamen devre dışı bırakılır ve imha edilir.
  * **İmha Edilen Slotun Kilitlenmesi (`TowerMovementController.cs`):** `GetAllCandidateSlots()` ve `FindBestSlot()` metotlarına `IsSlotDestroyed` ve `activeInHierarchy` kontrolleri eklendi. Oyuncu sürüklediği kuleyi imha edilmiş veya devre dışı bırakılmış slota bırakamaz; kule otomatik olarak eski yerine döner (Snap-back).
  * **Doğrusal Işın Kesişim Algılama & Hat Sınırlaması (`TowerCombatController.cs`):** 360 derecelik daire/küre taraması kaldırılarak yerine ışın kesişim mantığı (`IsTargetInBeam` ve `FindClosestEnemy`) getirildi. Kule sadece kendi koridorundaki ve lokal X genişliği ışın sınırları (`beamWidth * 2`) dahilindeki düşmanları hedef alabilir. Işın doğrultusunda düşman yoksa hedef seçilmez (`_currentTarget = null`) ve hasar verilmez. Düşman ışına girdiği anda kule hedefe kilitlenir ve hasar vermeye başlar.
  * **Aktif Slot Işın İzolasyonu (`onlyFireInActiveSlot`):** Kulelerin alt birleştirme ızgarasındayken (`MergeGrid`) yukarıya doğru ışın saçması engellendi; sadece savaş hattına (`ActiveTowersBG`) yerleştirilen kulelerin ışını aktif olur.
* **Sonuç & Sağlanan Fayda:** Video analizindeki ve maddelerdeki tüm mekanikler hatasız ve birbirine tam entegre olarak hayata geçirildi; düşmanlar koridorlarda muntazam yürür, hat bitiminde kuleyi veya savunma slotunu imha eder, kuleler sadece ışınlarına çarpan düşmanlara hasar verir.

---

### 🛠️ & 🐞 [GELİŞTİRME & BUG FIX]: Kule Ölümünde / Düşman Yol Sonunda ActiveSlot Otomatik Kapanması & 10 Seviye Üretimi ve 100 Seviyelik Master Data Planı
* **Tarih & Saat:** 2026-11-05 02:05:00 (GMT+3)
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/EnemyCombatController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/EnemyCombatController.cs)
  * [`Assets/Scripts/Game/Tower.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Tower.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Resources/ScriptableObjects/Levels/GameplayData_Level01.asset ... GameplayData_Level10.asset`](file:///d:/-Merge-Shooter-Cartoon/Assets/Resources/ScriptableObjects/Levels/)
  * [`LEVELS_100_MASTER_DATA.json`](file:///d:/-Merge-Shooter-Cartoon/LEVELS_100_MASTER_DATA.json)
  * [`LEVELS_100_DESIGN_PLAN.md`](file:///d:/-Merge-Shooter-Cartoon/LEVELS_100_DESIGN_PLAN.md)
  * [`generate_all_100_levels.ps1`](file:///d:/-Merge-Shooter-Cartoon/generate_all_100_levels.ps1)
  * [`Assets/Scripts/Game/Editor/LevelDataImporter.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/LevelDataImporter.cs)
* **Açıklama / İhtiyaç & Hata Tanımı:**
  1. Düşman koridorun sonuna geldiğinde: Kule varsa kuleye hasar vermesi ve kule canı 0'a inip yok olduğunda o ActiveSlot'un doğrudan kapanması (`SetActive(false)`). Eğer düşman yolun sonuna geldiğinde koridorda hiç kule yoksa da beklemeden ActiveSlot'un anında pasif edilip kapatılması.
  2. Her seviyeye özel GameplayData, EnemyDataSO ve TowerDataSO hazırlanması; ilk 10 seviyenin hemen oynanabilir şekilde üretilmesi.
  3. 100 seviyelik gerçekçi ve heyecan verici dengeleme ve veri planlamasının kalıcı bir dosyada yapılması ve istendiğinde tek hamlede oyuna aktarılabilmesi.
* **Uygulanan Çözüm / Yenilik:**
  * **Kule İmhası ve Boş Slot Kapanma Otomasyonu:**
    - `EnemyCombatController.cs`: Düşman yol sonuna geldiğinde kule yoksa `GameManager.Instance.DestroyActiveSlot(lane)` çağrısıyla slot anında pasif hale getirilir. Kule varsa kuleye saldırır; kule öldüğü anda (`IsDead`) kule kapatılır ve slot derhal imha edilerek devre dışı bırakılır.
    - `Tower.cs`: `HandleDeath()` metoduna aktif savaş slotu kontrolü eklendi; kule herhangi bir hasarla yok edildiğinde oturduğu ActiveSlot da otomatik olarak kapatılır.
  * **10 Seviye GameplayData Varlıklarının Üretimi:**
    - `GameplayData_Level01.asset` .. `GameplayData_Level10.asset` oluşturuldu.
    - Seviye 1'den Seviye 10'a kadar kule merge gereksinimleri (Tier 1'den Tier 9'a), canavar kademeleri (Goblin, Orc, Troll, Shadow Stalker, Stone Golem, Berserker, Ogre ve Boss Dragon Overlord) dengeli şekilde dağıtıldı.
  * **Seviye Yükleme Mimarisi (`GameManager.cs`):**
    - `currentLevelNumber` ve `loadLevelOnStart` alanları ile `LoadLevel(int levelNumber)` metodu eklendi.
  * **100 Seviyelik Master Data Planı & Otomatik İçe Aktarma:**
    - [`LEVELS_100_MASTER_DATA.json`](file:///d:/-Merge-Shooter-Cartoon/LEVELS_100_MASTER_DATA.json): 100 seviyenin tamamının kule sayıları, kademeleri, düşman sayıları, canavar kademeleri, spawn aralıkları, altın ve skor ödüllerini içeren ana veri dosyası oluşturuldu.
    - [`LEVELS_100_DESIGN_PLAN.md`](file:///d:/-Merge-Shooter-Cartoon/LEVELS_100_DESIGN_PLAN.md): 10 bölüm, boss mekanikleri ve ilerleme felsefesini içeren kapsamlı tasarım belgesi hazırlandı.
    - [`generate_all_100_levels.ps1`](file:///d:/-Merge-Shooter-Cartoon/generate_all_100_levels.ps1) & [`LevelDataImporter.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/LevelDataImporter.cs): İstenildiği anda tek tıkla veya tek komutla tüm 100 seviyeyi Unity içerisine `.asset` olarak aktaran araçlar sağlandı.
* **Sonuç & Sağlanan Fayda:** Hem savunma hattı slot kapanma mekaniği kusursuz hale getirildi hem de oyunun 10 seviyelik oynanabilirliği ve 100 seviyelik içerik altyapısı eksiksiz tamamlandı.

---

### 🛠️ [GELİŞTİRME]: LevelDatabaseSO, LevelManager ve GameManager Üzerinden Seviye İndeksi & Adı ile GameplayData Atama Mimarisi
* **Tarih & Saat:** 2026-11-05 02:22:00 (GMT+3)
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/Data/LevelDatabaseSO.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Data/LevelDatabaseSO.cs)
  * [`Assets/Scripts/Game/LevelManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/LevelManager.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Resources/ScriptableObjects/LevelDatabase.asset`](file:///d:/-Merge-Shooter-Cartoon/Assets/Resources/ScriptableObjects/LevelDatabase.asset)
  * [`Assets/Scripts/Game/Editor/LevelDataImporter.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/LevelDataImporter.cs)
  * [`generate_all_100_levels.ps1`](file:///d:/-Merge-Shooter-Cartoon/generate_all_100_levels.ps1)
* **Açıklama / İhtiyaç:**
  1. Tüm seviyelerin `GameplayData` ScriptableObject varlıklarını tek bir koleksiyonda barındıracak `LevelDatabaseSO` veritabanı ScriptableObject'inin oluşturulması.
  2. Proje genelinde seviye veritabanını tutan, ihtiyaç duyulan seviyeyi seviye indeksi (0-tabanlı veya 1-tabanlı) ya da seviye adı/ID'si üzerinden sunan `LevelManager` sınıfının yazılması.
  3. `LevelManager` sınıfının `GameManager.cs` içerisine entegre edilmesi; `GameManager` içerisindeki `gameplayData` özelliğinin bu sınıf aracılığıyla hem `level index` hem de `level name` türlerinde atanabilmesi (`SetLevelByIndex`, `SetLevelByNumber`, `SetLevelByName`).
* **Uygulanan Çözüm / Yenilik:**
  * **LevelDatabaseSO (`LevelDatabaseSO.cs` & `LevelDatabase.asset`):**
    - `List<GameplayData> levels` listesini barındıran ScriptableObject oluşturuldu.
    - `GetLevelByIndex(index)`, `GetLevelByNumber(levelNumber)`, `GetLevelByName(nameOrId)` ve `GetIndexOfLevel(data)` sorgu metotları eklendi.
    - `LevelDatabase.asset` Resources altına üretilerek ilk 10 seviye bağlandı.
  * **LevelManager Servis Bileşeni (`LevelManager.cs`):**
    - `LevelDatabaseSO` referansını tutan ve inspector'dan verilmediğinde Resources üzerinden otomatik yükleyen Singleton servis yazıldı.
    - `SelectLevelByIndex`, `SelectLevelByNumber`, `SelectLevelByName` ve `NextLevel` fonksiyonları eklendi; `OnLevelDataChanged` ve `OnLevelLoaded` olayları tanımlandı.
  * **GameManager Entegrasyonu (`GameManager.cs`):**
    - `[SerializeField] private LevelManager levelManager;` ve `TargetLevelName` alanları eklendi.
    - `SetLevelByIndex(int levelIndex)`, `SetLevelByNumber(int levelNumber)` ve `SetLevelByName(string levelNameOrId)` metotları yazılarak `gameplayData` atamasının doğrudan `LevelManager` aracılığıyla yapılması sağlandı.
    - `Awake()` ve `Start()` döngülerine `InitializeLevelManager()` eklendi.
  * **Otomasyon Güncellemeleri:**
    - `generate_all_100_levels.ps1` ve `LevelDataImporter.cs` araçları, 100 seviye üretildiğinde `LevelDatabase.asset` veritabanını da otomatik olarak 100 seviyeyle güncelleyecek şekilde güncellendi.
* **Sonuç & Sağlanan Fayda:** Oyunun seviye yönetimi modüler, SOLID prensiplerine uygun, test edilebilir ve hem indeks hem isim bazlı esnek bir veri katmanına kavuştu.

---

### 🛠️ [GELİŞTİRME]: Seviye ve Yönetici Sisteminin Unity Editörüne Entegrasyonu (Custom Inspectors & Scene Wiring)
* **Tarih & Saat:** 2026-11-05 02:27:00
* **İlgili Dosyalar:**
  * [`Assets/Scenes/Trail.unity`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scenes/Trail.unity)
  * [`Assets/Scripts/Game/Editor/GameManagerEditor.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/GameManagerEditor.cs)
  * [`Assets/Scripts/Game/Editor/LevelManagerEditor.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/LevelManagerEditor.cs)
  * [`Assets/Scripts/Game/Editor/LevelDatabaseSOEditor.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/LevelDatabaseSOEditor.cs)
* **Açıklama / İhtiyaç:**
  * Eklenen `LevelDatabaseSO`, `LevelManager` ve `GameManager` seviye yükleme mimarisinin Unity Editör ortamında sahneye (`Trail.unity`) bağlanması ve editör inspector'ı üzerinden kolayca yönetilebilecek görsel kontrol araçlarının hazırlanması.
* **Uygulanan Çözüm / Yenilik:**
  1. **Sahne (`Trail.unity`) Entegrasyonu:**
     - `GameManager` GameObject'ine `LevelManager` bileşeni eklendi.
     - `GameManager` üzerindeki `levelManager` referansı doğrudan bu bileşene bağlandı.
     - `LevelManager` üzerindeki `levelDatabase` alanı `Assets/Resources/ScriptableObjects/LevelDatabase.asset` varlığına bağlandı.
  2. **GameManager Custom Inspector (`GameManagerEditor.cs`):**
     - Seviye veritabanındaki tüm seviyeleri içeren dinamik açılır liste (dropdown) eklendi.
     - Tek tıkla seviye yükleme ve test butonları ("◀ Önceki", "▶️ Seviyeyi Yükle / Test Et", "Sonraki ▶") eklendi (Play mode'da canlı yükler, Edit mode'da sahneye doğrudan atar).
     - Aktif seviyenin Kule ve Düşman sayılarını, türlerini ve Gameplay ID'sini gösteren görsel önizleme paneli oluşturuldu.
     - LevelDatabase varlığına tek tıkla gitme ve 100 seviyeyi içe aktarma kısayolları eklendi.
  3. **LevelManager Custom Inspector (`LevelManagerEditor.cs`):**
     - Veritabanı durumunu gösteren bilgi kartı ve eksik olduğunda tek tıkla otomatik bulup bağlama butonu ("🔍 LevelDatabase'i Otomatik Bul & Bağla") eklendi.
     - Kayıtlı tüm seviyeleri detaylarıyla listeleyen kaydırılabilir liste ve "Göster" butonları eklendi.
  4. **LevelDatabaseSO Custom Inspector (`LevelDatabaseSOEditor.cs`):**
     - Resources klasöründeki tüm `GameplayData` varlıklarını otomatik tarayıp sıralı olarak veritabanına ekleyen "📂 Resources'tan Otomatik Tara & Ekle" butonu sağlandı.
* **Sonuç & Sağlanan Fayda:** Seviye sistemi Unity Editörü içerisinde eksiksiz ve kullanıcı dostu bir araç haline getirildi. Tasarımcılar kod yazmadan Inspector üzerinden istediği seviyeyi seçip anında önizleyebilir veya test edebilir.

---

## 📅 [2026-11-18 01:30:00] — Seviye Akışı, Dalga Sistemi, Zafer/Yenilgi Popupları ve Slot Hizalama Düzeltmeleri

### 🛠️ [GELİŞTİRME]: Seviye Akışı, Süre Dengelemesi ve Periyodik Düşman Dalgaları (Wave System)
* **Tarih & Saat:** 2026-11-18 01:30:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scripts/Game/Data/IGameplayData.cs`](Assets/Scripts/Game/Data/IGameplayData.cs)
  * [`Assets/Scripts/Game/Data/GameplayData.cs`](Assets/Scripts/Game/Data/GameplayData.cs)
  * [`Assets/Scripts/UI/WaveProgressUIController.cs`](Assets/Scripts/UI/WaveProgressUIController.cs)
  * [`Assets/Scripts/UI/LevelTimerController.cs`](Assets/Scripts/UI/LevelTimerController.cs)
  * [`Assets/Resources/ScriptableObjects/Levels/GameplayData_Level01.asset`](Assets/Resources/ScriptableObjects/Levels/GameplayData_Level01.asset) .. `10.asset`
* **Açıklama / İhtiyaç:**
  * Seviyede tüm düşmanlar kısa sürede öldürüldüğünde kalan süre boyunca düşman gelmiyor ve oyun duruyordu. Seviye süresi boyunca baskı kuracak periyodik dalga sistemi ve gerçekçi zaman sınırları gerekiyordu.
* **Uygulanan Çözüm / Yenilik:**
  1. `IGameplayData` ve `GameplayData` içerisine `WaveCount` alanı eklendi; Level 1-10 arası düşman sayıları ve süreleri dalga mantığına göre dengelendi (Level 1: 14 Düşman / 4 Dalga / 45s .. Level 10: 34 Düşman / 6 Dalga + Overlord Boss / 85s).
  2. `GameManager.CreateEnemiesSequentiallyCoroutine` periyodik dalga sistemiyle (`waveInterval = 8s`, `earlyClearGracePeriod = 2.5s`) güncellendi. Dalgadaki tüm düşmanlar öldürülürse 2.5 saniyelik taktiksel sürenin ardından yeni dalga başlar; öldürülemezse 8 saniye sonra baskı için yeni dalga hücum eder.
  3. `WaveProgressUIController` içine `SetWaveInfo` fonksiyonu eklenerek `TopBar` üzerinde `SEVİYE X - DALGA Y/Z` ve son dalgada `SON DALGA!` göstergeleri canlı hale getirildi.

---

### 🛠️ [GELİŞTİRME]: Zafer ve Yenilgi Popupları (Victory & Defeat Popups) ve Sonuç Akışı
* **Tarih & Saat:** 2026-11-18 01:30:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/UI/VictoryPopupController.cs`](Assets/Scripts/UI/VictoryPopupController.cs)
  * [`Assets/Scripts/UI/DefeatPopupController.cs`](Assets/Scripts/UI/DefeatPopupController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
* **Açıklama / İhtiyaç:**
  * Seviye başarıyla bittiğinde veya tüm koridorlar kaybedildiğinde sonuç ekranı açılmıyor, butonlar tepki vermiyordu.
* **Uygulanan Çözüm / Yenilik:**
  1. Sahnede inaktif duran `DefeatPopup` ve `VictoryPopup` nesnelerine güvenli erişim için singleton property'lerine `FindAnyObjectByType<...>(FindObjectsInactive.Include)` eklendi ve `GameManager` üzerine doğrudan seri referanslar bağlandı.
  2. `DefeatPopupController` ve `VictoryPopupController` içerisindeki "Tekrar Dene" ve "Sonraki Seviye" buton dinleyicileri her açılışta doğrulanarak (`EnsureListeners`) tıklanabilirlik garanti altına alındı.
  3. `GameManager.RestartCurrentLevel` ve `ProceedToNextLevelImmediate` akışları temizlenerek oyunun döngüsel seviye geçişi sorunsuz hale getirildi.

---

### 🐞 [BUG FIX]: Aktif Savaş Slotlarının (ActiveSlot) Sağa ve Yukarı Kayma Sorunu
* **Tarih & Saat:** 2026-11-18 01:30:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
* **Hata Tanımı:**
  * Oyun Play moduna alındığında `ActiveTowersBG` altındaki 6 yeşil aktif slot yukarı ve sağa doğru kayarak koridorların ve kulelerin üzerinde havada kalıyordu.
* **Kök Neden:**
  * `GameManager.LockLanesLayout()` metodunun çalışma anında her slotun `anchoredPosition` ve `sizeDelta` değerlerini el yordamıyla ezmesi ve ardından `HorizontalLayoutGroup` bileşenini kapatması (`hlg.enabled = false`). Anchor'ları `(0, 0)` olan slotlar serbest kalarak ofset nedeniyle sağa ve yukarı fırlıyordu.
* **Uygulanan Çözüm:**
  * `LockLanesLayoutCoroutine` çağrısı `Start()` içinden kaldırıldı; koordinat ezme ve layout kapatma kodları temizlendi.
  * Koridor imha edildiğinde (`DestroyActiveSlot`) slot nesnesi zaten kapatılmayıp yalnızca `Image` ve `Collider2D` pasif yapıldığı için `HorizontalLayoutGroup`'un açık kalması garanti edildi ve editörde tanımlanan tüm yerleşim değerleri %100 korundu.

---

### 🐞 [KRİTİK BUG FIX]: İlk Düşman Yolunda Düşman Doğmama ve Slot 0'ın Anında İmha Edilmesi
* **Tarih & Saat:** 2026-11-18 01:30:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/EnemyMovementController.cs`](Assets/Scripts/Game/EnemyMovementController.cs)
  * [`Assets/Scripts/Game/EnemyCombatController.cs`](Assets/Scripts/Game/EnemyCombatController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
* **Hata Tanımı:**
  * Seviye başladığında ilk koridorda (`EnemyRoads_0` / Lane 0) hiçbir zaman düşman doğmuyor ve slotların tamamı sağa kaymış gibi görünüyordu (Lane 0'da aktif yeşil kutu yoktu).
* **Kök Neden:**
  1. Oyunun ilk frame'inde (Frame 0), UI Layout pass henüz tamamlanmadığı için `EnemyRoads_0` nesnesinin `rect.height` değeri `0` dönüyor ve ilk düşman yolun tepesi yerine `(0, 0)` koordinatına yerleşiyordu.
  2. Frame 1'de `EnemyMovementController.Update` metodu `0 <= (0 + stoppingDistance)` koşulunu sağlayarak düşmanın henüz yürümeden yolun sonuna ulaştığını varsayıp `StopMoving()` çağırıyordu (`IsMoving = false`).
  3. `EnemyCombatController.Update` içerisinde koridor saldırı kontrolü hatalı olarak `!enemy.MovementController.IsMoving` şeklinde yazıldığı için doğan düşman "yolun sonuna geldi" sayılarak `ActiveSlot_0` nesnesini **Frame 1'de anında imha ediyordu**.
  4. Slot 0 imha edildiği için yeşil kutu gizleniyor ve `GameManager.CreateEnemyAtLane` Koridor 0'ı "yıkılmış" sayarak tüm düşmanları Koridor 1'e yönlendiriyordu.
* **Uygulanan Çözüm:**
  1. `EnemyMovementController` bileşenine `HasReachedEndOfRoad` durumu eklendi. Düşman artık yalnızca yol yüksekliği geçerliyken (`roadHeight > 50f`) ve fiziksel olarak taban sınırına (`bottomLimit`) indiğinde yolun sonuna gelmiş sayılır.
  2. `EnemyCombatController` içerisindeki `isAtEndOfRoad` kontrolü `!IsMoving` yerine `HasReachedEndOfRoad` ve düşmanın yolun alt sınırında (`anchoredPosition.y <= yMin + 150f`) olup olmadığı şartlarına bağlandı.
  3. `CreateEnemiesSequentiallyCoroutine` döngüsü başına `yield return null;` eklenerek UI Layout'un ilk frame'de kesinleşmesi sağlandı; düşman spawn pozisyonuna 450f fallback eklendi.
* **Sonuç & Sağlanan Fayda:**
  * Seviye 1 başladığında `ActiveSlot_0` sağlam ve görünür kalır.
  * İlk düşman dalgası eksiksiz olarak en soldaki Koridor 0'ın en tepesinden doğarak aşağı doğru yürür.

---

### 🐞 [BUG FIX]: Aktif Slot İmhası Sonrası Kayma Sorunu ve Koridor Hizalaması
* **Tarih & Saat:** 2026-11-19 00:45:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs)
* **Hata Tanımı:**
  * Bir aktif savaş slotu (ActiveSlot) düşman tarafından yok edildikten sonra kalan aktif slotlarda yatay eksende kayma yaşanıyor, kuleler ve mermiler önlerindeki düşman koridorlarının (EnemyRoad) hizasından çıkıyordu.
* **Kök Neden:**
  * `DestroyActiveSlot` metodu slot görselini kapatmak için `slotImage.enabled = false` yapıyordu. `Image` bileşeni devre dışı kaldığında Unity UI `HorizontalLayoutGroup` layout hesaplamasında slotun tercih edilen genişliğini (`preferredWidth`) kaybediyor ve kalan slotları eşit olmayan şekilde yeniden boyutlandırarak kaydırıyordu.
* **Uygulanan Çözüm:**
  * `GameManager.AlignActiveSlotsWithRoads()` metodu eklendi: Her slot üzerine `LayoutElement` bileşeni dinamik olarak tanımlandı (`flexibleWidth = 1, preferredWidth = -1, minWidth = 0`), böylece tüm slotların eşit dağılımı garanti altına alındı.
  * `LateUpdate()` içerisinde her bir aktif slotun dünya X pozisyonu, tam önündeki koridorun (EnemyRoad) dünya X pozisyonuna mutlak olarak kilitlendi.
  * `DestroyActiveSlot` sırasında `slotImage.enabled = false` yerine `slotImage.color = new Color(0, 0, 0, 0)` (tamamen şeffaf) yapıldı; böylece `Image` bileşeni layout motorunda aktif kalarak genişlik ve hiza yapısını %100 korurken görsel olarak gizlendi ve `Collider2D` kapatılarak etkileşimi sonlandırıldı.

---

### 🛠️ [GELİŞTİRME]: Düşman Dalgaları Bittiğinde Hedef Sayıya Ulaşılamadıysa Doğrudan Seviye Yenilgisi (Level Failed)
* **Tarih & Saat:** 2026-11-19 00:45:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scripts/Game/Data/LevelPerformanceResult.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Data/LevelPerformanceResult.cs)
  * [`Assets/Scripts/UI/DefeatPopupController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/UI/DefeatPopupController.cs)
  * [`Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs)
* **Açıklama / İhtiyaç:**
  * Düşmanlar aktif slotu yok ettikten sonra disable oluyordu. Bu düşmanlar oyuncu tarafından öldürülmediği için kill sayacı artmıyordu ve düşman dalgaları tamamen bittiğinde hedef düşman sayısına erişilemediğinde oyun zafer veremediği gibi süre bitene kadar gereksiz yere asılı kalıyordu.
* **Uygulanan Çözüm / Yenilik:**
  1. `DefeatReason` enum'ına `EnemyTargetNotReached = 3` seçeneği eklendi.
  2. `DefeatPopupController.ShowDefeat` metodu `EnemyTargetNotReached` durumu için "GÖREV BAŞARISIZ!" başlığı ve "Düşman dalgaları sona erdi ancak hedef düşman sayısına ulaşılamadı!" açıklamasıyla zenginleştirildi.
  3. `GameManager.DestroyActiveSlot` içerisinde koridor üzerindeki düşmanlar disable edilirken `_livingEnemies` takip listesinden de eş zamanlı olarak temizlendi.
  4. `GameManager.CheckVictoryCondition` metodu güncellendi: Düşman dalgaları bittiğinde (`_currentEnemyIndex >= targetCount`) ve sahnede canlı düşman kalmadığında (`_livingEnemies.Count == 0`), eğer `_killedEnemiesCount < targetCount` ise süre beklenmeden doğrudan `TriggerDefeat(DefeatReason.EnemyTargetNotReached)` tetiklenerek seviye anında Failed durumuna geçirildi.
  5. `CreateEnemiesSequentiallyCoroutine` sonuna sahnede kalan son düşmanların bitmesini bekleyen döngü eklendi; son düşman öldüğünde veya yok olduğunda anında zafer/yenilgi kararı verilmesi sağlandı.

---

### 🚀 & 🎵 [GELİŞTİRME & BUG FIX]: Kule Mermi Fiziği, ActionArea Arayüzü & Buton Fonksiyonları ve Gameplay Müzik Sistemi
* **Tarih & Saat:** 2026-11-19 23:00:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/Projectile.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Projectile.cs)
  * [`Assets/Scripts/Game/TowerCombatController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/TowerCombatController.cs)
  * [`Assets/Scripts/Game/TowerMovementController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/TowerMovementController.cs)
  * [`Assets/Scripts/UI/ActionAreaController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/UI/ActionAreaController.cs)
  * [`Assets/Scripts/Game/AudioManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/AudioManager.cs)
  * [`Assets/Resources/Audio/BGM_Gameplay.wav`](file:///d:/-Merge-Shooter-Cartoon/Assets/Resources/Audio/BGM_Gameplay.wav)
  * [`Assets/Scripts/Game/Editor/SetupActionAreaAndAudio.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/SetupActionAreaAndAudio.cs)
  * [`Assets/Scenes/Trail.unity`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scenes/Trail.unity)
* **Açıklama / İhtiyaç & Hata Tanımı:**
  1. Kule mermileri fırlatıldığında hedefe doğru uçmak yerine anlık olarak görünüp kayboluyordu. Mermilerin hedefe doğru görünür, akıcı ve gerçekçi uçuş yapması gerekiyordu.
  2. ActionArea altındaki butonların (ShopBtn, BuyBtn, UpgradeBtn, TrashBtn) referans görselle birebir uyumlu hale getirilmesi (mor 2000 kule butonu, yeşil 2300 kalkan butonu, turuncu dükkan, sarı-turuncu çöp kovası).
  3. ActionArea butonlarının işlevlerinin eksiksiz tanımlanması:
     - Turuncu Dükkan: ShoppingWindow açma/kapama.
     - Mor Kule (2000): Alt ızgaradaki boş slota Tier 1 kule satın alma ve oluşturma.
     - Yeşil Kalkan (2300): Savunma hattındaki kulelerin canını doldurma ve maksimum kalkan/can bonusu ekleme.
     - Sarı-Turuncu Çöp (Trash): Kulelerin bu butona sürüklenip bırakılmasıyla (IDropHandler) veya tıklanarak silinmesi ve 1000 altın iadesi yapılması.
  4. Özgün, keyifli ve cartoon atmosferine uygun gameplay arka plan müziğinin oluşturulması.
  5. Gameplay müziğinin Unity Trail sahnesine entegre edilmesi ve başlangıçta döngüsel çalması.
  6. TopBar üzerindeki ses ikonuna tıklanarak müziğin açılıp kapatılması ve `PlayerPrefs` (`BGM_Enabled`) ile kaydedilmesi.
  7. Gameplay başladığında kayıtlı değere göre müziğin başlatılması veya susturulması.
* **Uygulanan Çözüm:**
  * **1. Mermi Fiziği ve Akıcı Uçuş:**
    - `Projectile.cs`: Kök neden olan dünya koordinatı (`transform.position` ~3-5 birim) ile UI piksel yarıçapı (`hitRadius` = 50px) kıyaslama hatası giderildi. Çarpışma kontrolü aynı koridor (EnemyRoad) içerisindeki `anchoredPosition` delta farkı (`diff.y <= hitRadius`) üzerinden yapılandırıldı. Ekran sınır kontrolleri UI screen koordinatlarına taşındı. Mermi hızı 850 px/saniye seviyesine çekilerek kule namlusundan düşmana kadar olan seyahati net ve keyifli bir şekilde görünür kılındı.
    - `TowerCombatController.cs`: Merminin doğuş konumu (`CreateSingleBullet`), kulenin `firePoint` dünya koordinatından koridor yerel koordinatına dönüştürülerek tam namlu çıkış noktasına hizalandı.
  * **2 & 3. ActionArea Arayüzü ve Buton Fonksiyonları:**
    - `ActionAreaController.cs` yazıldı ve `ActionArea` nesnesine bağlandı:
      - **Dükkan (Turuncu):** `ShoppingWindow` modalını açar, modal içerisindeki `CloseButton` ile kapatır.
      - **Kule Satın Alma (Mor / 2000 Altın):** `btn 04.png` üzerinde Gun01 kule görseli, kalkan rozeti ve "2000" TextMeshProUGUI metni ile düzenlendi. Tıklandığında 2000 altın harcar ve boş grid slotunda Tier 1 kule oluşturur.
      - **Savunma/Kalkan (Yeşil / 2300 Altın):** `btn02.png` üzerinde kalkan ikonu ve "2300" TextMeshProUGUI metni ile düzenlendi. Tıklandığında 2300 altın harcar, hattaki aktif kulelerin canını fuller ve maksimum can/kalkan bonusu (`+40 HP`) kazandırır.
      - **Çöp Kutusu (Sarı-Turuncu / 1000 Altın İadesi):** `btn03.png` üzerinde `bin icon.png` ile düzenlendi. `TowerMovementController` ve `IDropHandler` entegrasyonu sayesinde oyuncu bir kuleyi çöp kutusuna sürükleyip bıraktığında kule anında geri dönüştürülerek kasaya 1000 altın iade edilir. Butona doğrudan tıklandığında da ızgaradaki kuleyi geri dönüştürür.
  * **4, 5, 6 & 7. Gameplay Müziği ve Kalıcı Ses Sistemi:**
    - `Assets/Resources/Audio/BGM_Gameplay.wav`: 44.1 kHz, 16-bit PCM Stereo formatında 30 saniyelik neşeli, enerjik ve kusursuz loop alan özgün cartoon tema müziği sentezlenerek projeye eklendi.
    - `AudioManager.cs`: Singleton olarak `GameManager` nesnesine entegre edildi. `AudioSource` üzerinden döngüsel BGM oynatır.
    - `PlayerPrefs` üzerinde `BGM_Enabled` (1: Açık, 0: Kapalı) anahtarı ile durum kalıcı olarak saklanır.
    - TopBar'daki `SettingsBtn` butonu ve `sound on.png` / `sound off .png` ikonları `AudioManager.ToggleMusic()` fonksiyonuna bağlandı. Tıklandığında ikon anında değişir ve ses açılıp kapanır.
    - Gameplay başlangıcında (`Start()`), `IsMusicEnabled` kayıtlı değeri okunur ve buna göre BGM doğrudan başlatılır veya susturulur.
* **Sonuç & Sağlanan Fayda:**
  - Kule mermileri namludan hedefe kadar akıcı ve net bir şekilde uçarak düşmana çarptığında hasar uygular.
  - ActionArea butonları referans ekran görüntüsüyle birebir aynı görünüme kavuştu ve tüm butonlar kusursuz çalışır hale getirildi.
  - Oyun için özgün ve kaliteli cartoon arka plan müziği oluşturularak Unity sahnesine entegre edildi ve ayarları kalıcı olarak kaydedilen müzik açma/kapama sistemi tamamlandı.

---

### 🧪 & 🐞 [BUG FIX]: Kabul Testleri ve Test Runner Hatalarının Tamamen Çözülmesi (19/19 Test Başarılı)
* **Tarih & Saat:** 2026-11-20 01:25:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Game/Editor/SetupActionAreaAndAudio.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/SetupActionAreaAndAudio.cs)
  * [`Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs)
  * [`Assets/Scripts/Game/EnemyCombatController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/EnemyCombatController.cs)
  * [`Assets/Scripts/Game/EnemyMovementController.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/EnemyMovementController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Resources/ScriptableObjects/Levels/GameplayData_Level01.asset`](file:///d:/-Merge-Shooter-Cartoon/Assets/Resources/ScriptableObjects/Levels/GameplayData_Level01.asset)
* **Hata Tanımı & Kök Neden:**
  1. `CS0103`: `SetupActionAreaAndAudio.cs` içerisindeki gereksiz `[InitializeOnLoad]` ve namespace uyuşmazlığı script derlemesini engelliyor, bu nedenle yapılan düzeltmeler DLL'e yansımıyordu.
  2. `Requirement1_TowerHealthBar... (Expected: 0, But was: 14)`: Test ortamında `_activeTowersBgObj` nesnesi bir ebeveyne sahip olmadan sahne kökünde (scene root) üretildiği için `SetAsFirstSibling()` kök nesneler üzerinde 0 yapamıyordu.
  3. `Requirement2_Enemy_DirectlyDestroysActiveSlot... (Expected: True, But was: False)`:
     - `EnemyCombatController.Initialize()` metodu `movementController.OnReachedTarget` eventine abone olmuyordu.
     - `HandleLaneDefenseEngagement()` içerisinde `GameManager.Instance` statik örneği test mock nesnesi yerine null ya da sahnedeki GM'e baktığı için slot imhası mock GM üzerinde tetiklenmiyordu.
  4. `Requirement_ActiveSlot_And_EnemyRoad_RemainAligned... (Expected: 0.0d, But was: 1.0d)`: `GameManager.Instance` referansı test nesnesine bağlanmadığı için `DestroyActiveSlot` mock slot görselinin alfasını 0 yapamıyordu.
  5. `Requirement_Enemy_AttacksWhenInFiringRange... (Expected: True, But was: False)`: CS0103 derleme hatası nedeniyle prefab ve kod menzil çarpanı derlenmemişti.
* **Uygulanan Çözüm:**
  - `SetupActionAreaAndAudio.cs`: `[InitializeOnLoad]` kaldırıldı, temiz menü işlevi korundu ve derleme hatası CS0103 giderildi.
  - `GameManager.cs`: `public static GameManager Instance { get; set; }` yapılarak test ortamında mock GameManager'ın atanabilmesi sağlandı.
  - `MergeShooterAcceptanceTests.cs`:
    - `SetUp()` içerisinde `_mockCanvasObj` oluşturuldu; `_activeTowersBgObj`, `_mergeGridObj` ve `_enemyRoadsObj` bunun altına taşındı. `SetAsFirstSibling()` ile ilk sibling (0) olması sağlandı.
    - `GameManager.Instance = _gameManager` ataması yapıldı, `TearDown()` içinde temizlendi.
  - `EnemyCombatController.cs`: `Initialize(parentEnemy, lane)` içerisinde `MovementController.OnReachedTarget` aboneliği eklendi. `HandleLaneDefenseEngagement` başında `enemy` null kontrolü sağlandı.
  - `TowerCombatController.cs`: `_lastFireTime` başlangıç değeri `-999f` olarak ayarlandı (önceden varsayılan 0f olduğu için EditMode testlerinde `Time.time == 0` anında bekleme süresi `fireCooldown` takılıyor ve ilk atış engelleniyordu). `InitializeAmmo` içerisinde de `-999f` sıfırlanarak kule oluşturulur oluşturulmaz ilk atışa hazır olması garanti edildi.
* **Sonuç & Sağlanan Fayda:**
  - **19 Kabul Testinin 19'u da (19/19 - %100) başarıyla geçti!**
  - Hem Unity Test Runner penceresinde hem de `Tools -> Run Merge Shooter Acceptance Tests` menüsünde sıfır hata ile tüm testler yeşile döndü.

### 🛠️ [GELİŞTİRME]: Sürtünmesiz İlk Açılış (Zero-Friction First Open) ve Ödüllü Hesap Bağlama (Faz 2 — Adım 9)
* **Tarih & Saat:** 2026-12-11 01:15:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/Authentication/Managers/AuthenticationManager.cs`](Assets/Scripts/Authentication/Managers/AuthenticationManager.cs)
  * [`Assets/Scripts/Authentication/UI/AuthenticationUIController.cs`](Assets/Scripts/Authentication/UI/AuthenticationUIController.cs)
  * [`Assets/Scripts/UI/PauseMenuController.cs`](Assets/Scripts/UI/PauseMenuController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs`](Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs)
* **Açıklama / İhtiyaç:** İlk açılışta oyuncunun Login duvarında takılmadan doğrudan Misafir oturumuyla oyuna girmesi, çevrimdışı durumda yerel misafir fallback'i ile devam edebilmesi, yalnızca açıkça çıkış veya hesap silme sonrası `SignIn` ekranının açılması ve sosyal hesap bağlamada tek seferlik +50 Elmas ödülü sunulması.
* **Uygulanan Çözüm / Yenilik:**
  1. `AuthenticationManager.TryRestorePreviousSessionAsync` açık çıkış/hesap silme bayrağı (`Auth_RequireExplicitSignIn`) yoksa otomatik Misafir oturumu açacak, ağ/Firebase erişilemiyorsa `ActivateOfflineGuestFallback()` ile yerel misafir kimliği (`Auth_LocalGuestId`) oluşturacak şekilde güncellendi.
  2. `AuthenticationManager.TryGrantAccountLinkReward` ile ilk kez Google/Facebook/Apple hesabı bağlandığında tek seferlik `+50 Elmas` ödülü eklendi; `PauseMenuController` içine misafir oturumlar için `OpenAccountLinkingFromPause` bağlandı.
  3. `GameManager.BeginCombatNow()` ile `K01` hazırlık evresini oyuncu istediğinde anında başlatma desteği eklendi.
* **Sonuç & Sağlanan Fayda:** Unity EditMode test runner üzerinde **67/67** test geçti; yeni oyuncu tek dokunuş gerektirmeden doğrudan Seviye 1'e girebilir hale geldi.

### 🛠️ [GELİŞTİRME]: Etkileşimli Mikro-Öğretici (Seviye 1 & 2) ve Merge Önizleme Rehberi (Faz 2 — Adım 10)
* **Tarih & Saat:** 2026-12-11 01:18:00
* **İlgili Dosyalar:**
  * [`Assets/Scripts/UI/MergePreviewController.cs`](Assets/Scripts/UI/MergePreviewController.cs)
  * [`Assets/Scripts/UI/MicroTutorialController.cs`](Assets/Scripts/UI/MicroTutorialController.cs)
  * [`Assets/Scripts/Game/GameManager.cs`](Assets/Scripts/Game/GameManager.cs)
  * [`Assets/Scripts/Game/TowerMovementController.cs`](Assets/Scripts/Game/TowerMovementController.cs)
  * [`Assets/Scripts/SaveSystem/Models/DataModels.cs`](Assets/Scripts/SaveSystem/Models/DataModels.cs)
  * [`Assets/Scripts/Game/Editor/SetupLevelFlowUIEditor.cs`](Assets/Scripts/Game/Editor/SetupLevelFlowUIEditor.cs)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
  * [`Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs`](Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs)
* **Açıklama / İhtiyaç:** `NEW-FEATURE-003` ve Faz 2 Adım 10 kapsamında sürükleme sırasında oyuncunun birleşme sonucunu (`NextTier`, yeni hasar), Tier 10 engelini ve aktif koridorun savunmasız kalma riskini anlık görmesi; Seviye 1–2'de ise oyunu kilitlemeyen, el/ok animasyonlu ve kalıcı atlanabilen (`Skip`) mikro-öğretici sunulması.
* **Uygulanan Çözüm / Yenilik:**
  1. `GameManager.TryGetMergePreview` ve `TowerMovementController.OnDragPreviewUpdated` ile sürükleme sırasında hedef slota göre anlık Merge önizlemesi ve kaynak koridor boşalma tespiti bağlandı.
  2. `MergePreviewController` ile `T{N}+T{N} → T{N+1}`, `MAX TIER (10)` ve `HAT X BOŞALIR!` uyarı rozetleri non-blocking katmanda gösterildi.
  3. `MicroTutorialController` ile kesin sıralı `1/3 DragToActiveSlot → 2/3 BuyFirstTower → 3/3 MergeMatchingTowers` akışı `PlayerData.TutorialCompleted` kalıcılığı ve `Atla` düğmesiyle kuruldu; öğretici aktifken (`IsTutorialBlockingCombat`) düşman spawn'ı ve savaş süresi bekletilecek şekilde `GameManager` güncellendi; sahne başlangıcında editör kule klonları temizlendi (`ClearAllTowersInScene`) ve `Trail.unity` içine kaydedildi.
* **Sonuç & Sağlanan Fayda:** Unity EditMode üzerinde **70/70** test hatasız geçti; yeni oyuncular ilk 2 seviyede ek açıklama olmadan yönlendirilirken hatalı/riskli sürüklemeler önceden görünür hale geldi.

---
### 🛠️ [GELİŞTİRME]: Tutorial Asset Görsel Entegrasyonu (Faz 2 — Adım 10A)

* **Tarih:** 2026-12-11
* **İlgili Dosyalar:**
  * [`Assets/Art/UI/Tutorial/CraftPix/`](Assets/Art/UI/Tutorial/CraftPix/SOURCE_AND_LICENSE.md) (`Hand1.png`, `Hand2.png`, `Arrow.png`, `Circle.png`)
  * [`Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab`](Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab)
  * [`Assets/Scripts/UI/Tutorial/TutorialPointerPresenter.cs`](Assets/Scripts/UI/Tutorial/TutorialPointerPresenter.cs)
  * [`Assets/Scripts/UI/Tutorial/README.md`](Assets/Scripts/UI/Tutorial/README.md)
  * [`Assets/Scripts/UI/MicroTutorialController.cs`](Assets/Scripts/UI/MicroTutorialController.cs)
  * [`Assets/Scripts/Game/Editor/SetupLevelFlowUIEditor.cs`](Assets/Scripts/Game/Editor/SetupLevelFlowUIEditor.cs)
  * [`Assets/Scenes/Trail.unity`](Assets/Scenes/Trail.unity)
  * [`Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs`](Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs)
* **Açıklama / İhtiyaç:** Adım 10 mikro-öğreticisinin yer tutucu işaretçisini (`▲` + sarı kutu) `Tutorial_Assets.zip` içindeki CraftPix Type 2 çizgi el/ok/halka görselleriyle değiştirmek; sürükleme ve pause sırasında yalnızca işaretçiyi gizleyip `IsTutorialBlockingCombat` ve `Atla` sözleşmesini korumak.
* **Uygulanan Çözüm / Yenilik:**
  1. `Hand1.png`, `Hand2.png`, `Arrow.png`, `Circle.png` seçilerek Sprite (2D & UI) olarak import edildi (`Max Size` 256/512, mipmap ve Read/Write kapalı).
  2. `TutorialPointerPresenter` ve `MicroTutorialOverlay.prefab` oluşturuldu; `Hand1` ve `Hand2` parmak ucu pivotları ortak `HandTipPivot` altında hizalandı; tüm görseller `raycastTarget = false` ve `PointerLayer` `blocksRaycasts = false` yapıldı.
  3. `MicroTutorialController`, sürükleme (`OnDragPreviewUpdated`/`Cleared`) ve pause (`OnPauseOpened`/`Closed`) olaylarına bağlandı; `SetupLevelFlowUIEditor` ile `Trail.unity` içine idempotent kuruldu.
* **Sonuç & Sağlanan Fayda:** Unity EditMode üzerinde **71/71** test geçti (`Step10A_TutorialVisualPresenter_NonBlocking_DragAndPauseHiding_And_Fallback` dahil). Sıradaki aktif iş **Faz 2 — Adım 11**'e ilerletildi.

---

## 📋 Gelecek Kayıtlar İçin Standart Şablon (Template)

Yeni bir geliştirme veya hata düzeltmesi yapıldığında bu dosyaya aşağıdaki formatta ekleme yapınız:

```markdown
### 🛠️ / 🐞 [GELİŞTİRME / BUG FIX]: <Başlık>
* **Tarih & Saat:** YYYY-MM-DD HH:mm:ss
* **İlgili Dosyalar:** [`Yol`](DosyaYolu)
* **Açıklama / Hata Tanımı:** <Detaylı açıklama>
* **Uygulanan Çözüm / Yenilik:** <Nasıl çözüldü / ne eklendi>
* **Sonuç & Sağlanan Fayda:** <Test sonuçları ve kazanım>
```

