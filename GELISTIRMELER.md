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

