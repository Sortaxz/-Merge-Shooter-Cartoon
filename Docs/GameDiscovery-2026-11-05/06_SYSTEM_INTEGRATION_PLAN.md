# SYSTEM INTEGRATION PLAN

Bu plan gelecekteki uygulama içindir; şu anda kod/sahne/asset değişikliği yoktur. Ayrıntı belgesindeki kısa dosya gösterimleri aynı klasörde ayrı gerçek dosyaları ifade eder.

## Mimari sahiplik

| Sorumluluk | Mevcut bağlantı noktası | Hedef sahip / işlem |
|---|---|---|
| Seviye çözümleme | LevelManager, LevelDatabaseSO | Aynı kalır: ID→GameplayData. Yükleme sonucu tur başlatma olayı değildir. |
| Tur yaşam döngüsü | GameManager.Start/LoadLevel | Yeni BattleSessionController: reset, preparation, combat, pause, sonuç. |
| Nesne üretimi | IGameFactory/GameFactory | Aynı fabrika; pasif deneme üretimi ve commit/rollback eklenir. |
| Aktif nesneler | Factory CreatedTowers/CreatedEnemies | Factory üretim listesi, SessionEntityRegistry canlılık/lane kümesi; karşılıklı invariant test edilir. |
| Spawn zamanı | GameManager coroutine | Tek SpawnSchedule ve BattleClock; UI ve üretim aynı kaynağı okur. |
| Slot durumu | GameManager destroyed set ve Transformlar | GameManager merkezî slot API; Restore/occupancy/immuneUntil kontrollü genişletme. |
| Hasar | TowerCombat/EnemyHealth/TowerHealth | Tek hasar yolu korunur; modifier ve sourceKind eklenir. |
| Saha upgrade | TowerUpgradeController | Mevcut config/stat API korunur; yetkili UpgradePurchaseService tahsil eder. |
| Ekonomi | PlayerData alanları/ölüm logu | BattleEconomyService session Supply; RewardTransaction kalıcı Gold. |
| Ekran | UIManager/UIScreen/ScreenType | Aynı uGUI yaklaşımı; ayrı presenterlar ve sona eklenen enum değerleri. |
| Profil | SaveManager/DefaultSaveSystem/CloudSyncStorage | Ready, revizyon, hesap kapsamı, tek sıralı commit hattı. |

GameManager'a bütün yeni kurallar eklenmez. Eski public üretim metodları korunabilir ama BattleSession dışındaki çağrılar session/durum doğrulamasından geçer. Editör test butonları “yalnız veri ata” ve “temiz tur başlat” ayrımını açık yansıtacak şekilde `Assets/Scripts/Game/Editor/GameManagerEditor.cs` içinde gelecekte güncellenir.

## Bağlantı sözleşmeleri

Yeni olaylar `sessionId, entityId, simulationStep` taşır. Event adları öneridir; uygulama sırasında oluşturulacaktır:

| Olay | Üretici | Tüketici | Biriciklik |
|---|---|---|---|
| SessionReady | BattleSessionController | HUD, ikmal, doktrin | session başına 1 |
| EntitySpawnCommitted | Factory adapter | Registry, forecast, archive | spawnId başına 1 |
| DamageResolved | Tek hasar hattı | Charge, VFX, yerel QA kaydı | attackId başına 1 |
| EntityDied | Health→Registry | İkmal, arşiv, sonuç | entityId başına 1 |
| SlotDestroyed | GameManager | Recovery, forecast, boss HUD, sonuç | tur/lane başına 1, restore sonrası yeni generation |
| MergeCommitted | MergeTransaction | Rehber, mastery, capacitor | transactionId başına 1 |
| WaveCleared | BattleSessionController | Doctrine/intermission | segment başına 1 |
| BattleEnded | BattleSessionController | Profil/sonuç/sefer | session başına 1 |
| ProfileCommitted | SaveManager | Menü ve kayıt durumu | revision başına 1 |

`EntityDied` görsel ölümü tamamlanınca değil health ilk sıfıra düştüğünde gelir. Disable/despawn ölüm ödülü vermez. Registry öldü işaretini hemen koyar; animasyon sonradan temizlenebilir. Olaydan sahne listesi değişirken koleksiyon iterasyonu snapshot/ertelenmiş queue kullanır.

`EntityBreached` ayrı yeni olaydır: yol sonunda kapalı slot bulan veya slotu yeni kapatan düşman savaşçı kümesinden çıkarılır ve temizlenir. Death eventine dönüştürülmez;004 ödülü ve 010 öldürüldü kaydı vermez.001 sonuç canlılık hesabı bu olayı dinler. Bu entegrasyon olmadan kapalı lane'de duran hedeflenemeyen düşmanlar sonucun gelmesini engelleyebilir. Sonuç invariantı: spawned=killed+breached+active; hata/despawn iptalinde tur Error veya Cancelled olduğu için zafer üretilmez.

## Aynı adımda işlem sırası

1. Kullanıcı komutunu al; geçerli session/durum ve rezervasyonları doğrula.
2. Vadesi gelen spawnları üret; başarısızlık Error yapar. Önizleme cursor'ı yalnız başarılı üretimle ilerletilir.
3. Hareket ve hedef sorgularını güncelle; geçersiz/ölü hedefleri çıkar.
4. Sıralı attackId ile hasarı çöz; ölüm idempotent işaretlenir. Aynı anda öldürülmüş bossun bekleyen özel saldırısı çalışmaz.
5. Ölüm/slot kaybı/aura temizliği/işlem iptallerini çöz. Son hat kaybı Lost olarak işaretlenir.
6. Recovery/merge gibi commitleri son canlılık kontrolüyle uygula; Lost işaretliyse yeni kurtarma commit etme.
7. Sonuç önceliği Error→Lost→Won. Sonuç eventini yalnız bir kez yayımla; ara dalga bitişi final değil Intermission olur.

Mevcut MonoBehaviour Update sırasına tesadüfen güvenilmez. Yeni BattleSession simülasyon fazlarını koordine eder; ilk geçişte mevcut controller Update çağrıları Tick adapterlarına taşınır. **001 kapsamına ayrıca `EnemyMovementController.cs`, `EnemyCombatController.cs`, `TowerCombatController.cs`, `TowerMovementController.cs`, `Tower.cs` ve `Enemy.cs` durum gate/registry bağlantısı için dahildir**; bu refaktör oynanış kuralı değiştirmeden baseline karşılaştırmasıyla yapılır. Sabit tekrar 011 için komutlar belirli simülasyon adımlarına işlenir; V 1 cihazlar arası bit düzeyinde fizik determinizmi vaat etmez.

## Ortak modifier ve hasar sırası

Kule temel hasarı → 005 ilk salvo katsayısı → 007 geçici doktrin katsayısı → iskalama → 009 alınan hasar katsayısı → düşman block → max(1,ham−EffectiveArmor). EffectiveArmor=base Armor+006 tek kaynak etkin bonus. 012 echo doğrudan source temel hasar×0.5 ile başlar; salvo/doktrin/charge tekrar tetiklemez, kalan iskalama/block/zırh yolu aynıdır. Kullanılan sourceKind NormalTower/Enemy/BossSlam/Echo olarak açık enumdur.

Reload başlarken süre snapshotı alınır; ortada doktrin kazanmak o reloadı yeniden başlatmaz. Upgrade mevcut davranışla şarjörü yeniler; mod değiştirme yenilemez. Merge yeni örneğe geçtiği için ammo tam, saha upgrade 1, charge 0 ve kişisel geçici timerlar 0 olur. Seçili doktrin run sahibinden yeni örneğe kurallarıyla bağlanır.

## Kayıt sözleşmesi ve migration

Yeni öneri `Assets/Scripts/SaveSystem/Models/SaveEnvelope.cs`: envelopeVersion=1, ownerId, deviceId, revision, parentRevisionId, revisionId GUID, payloadSchemaVersion, payloadHash, payload. Payload mevcut JSON/AES hattıyla taşınabilir; hash bozulma tespiti içindir, istemci hilesine karşı güvenlik iddiası değildir. Firebase canlı kuralları bu keşifte incelenmedi; sunucu otoritesi veya satın alma güvenliği varsayılmaz.

- Yerel yollar hesap kapsamlıdır: sanitized/hash ownerId klasörü + PlayerData.save. Misafir ayrı guest cihaz kimliği kullanır. Hesap değişiminde mevcut yazım kuyruğu bitirilir/iptal durumu çözülür; başka hesap payloadı yeni hesaba yüklenmez.
- Önce yerel ve bulut adayları okunur; yalnız yerel Exists nedeniyle bulut atlanmaz. JSON/decrypt/hash/schema doğrulanmadan yerel üzerine yazılmaz. Bozuk aday yedeğe alınır; geçerli diğer aday kullanılabilir. İkisi de bozuksa kurtarma ekranı, sessiz yeni profil yok.
- Aynı revisionId: aynı kayıt. Biri diğerinin doğrulanmış soyundan geliyorsa yeni olan seçilir. V 1 son 32 revisionId soyunu saklar; soy belirsizse çatışma sayılır. Sadece büyük revision veya cihaz saatine göre kazanan seçme.
- Çatışmada oyuncuya iki profilin seviye/Gold/son kayıt özetini göster ve **bu cihazı kullan / bulutu kullan** seçtir. Otomatik Gold toplama/max yok. Seçimden önce iki aday ayrı yedek kalır. Arşiv/rozetler istenirse sonraki sürümde set union yapabilir; V 1 tek seçili snapshotı bütünüyle kullanır.
- Yerel commit: snapshot serialize/doğrula → tmp yaz → geri okunup doğrula → mevcut dosyayı yedekle → atomik replace. Aynı anda tek yazım; sonuç transactionId aynı snapshotta. Ağ yüklemesi sonrası hata yerel başarıyı geri almaz; “cihazda kayıtlı, bulut bekliyor” görünür. Sunucuya koşulsuz üzerine yazma yerine önce soy kontrolü yapılır; sunucu yarış garantisi olmayan V 1'de ikinci cihaz çakışması bir sonraki yüklemede kullanıcı seçimine gider.
- SaveGameAsync önce WorldTimeApi çağrısı beklediği için yerel commit ağ bağımlı olmamalı. Yerel kaydı önce tamamla; zaman servisi metadatası başarısızlığı oyunu bloke etmez. Oyun sürelerini bu servisten alma.
- Kapanış eventine güvenme: zafer, satın alma, düğüm sınırı güvenli checkpointlerdir. OnPause son tamamlanmış snapshotı kuyruğa alır. Henüz başarılı yerel kayıt yoksa UI bunu açık tutar.

Migration sırası: mevcut PlayerData 2 →3 kampanya →4 Gold long ve transaction kayıtları →5 arşiv/kozmetik →6 sefer. Her geçiş idempotent, Currency/Gems/Towers/PurchasedItems korunur; bütün eski sürümler sırayla taşınır. Gelecek sürüm açılmaz; eski uygulama yeni profili sıfırlamaz. Yeni SaveEnvelope eski zarfı olmayan dosyayı legacy aday olarak okuyup yedekledikten sonra sarar. Mevcut migration örneğindeki V 1→V 2 Gems 100 davranışı tekrar tekrar uygulanmamalı.

## Sahne, varlık ve yayın güvenliği

Trail kopyasında önce entegrasyon doğrula; mevcut kullanıcının değişikliklerini ezme. EnemyRoads ve ActiveSlots eşlemesini Inspector referanslarıyla 6:6 doğrula. `Assets/Resources/ScriptableObjects/LevelDatabase.asset` yalnız mevcut geçerli seviyeleri tutsun. 100 importer'ı bu keşifte çalıştırma; gelecekte 100 seviye üretimiyle yeni özellik konfigürasyonları ayrı görevlerdir.

Yeni test assemblyleri gelecekte `Assets/Tests/EditMode/` ve `Assets/Tests/PlayMode/` altında oluşturulur; paket/assembly referansları Unity sürümüyle uygulama anında doğrulanır. Şu anda test altyapısı varmış gibi kabul edilmez. Cihaz testinden önce boş EditorBuildSettings listesine Trail bilinçli eklenir. Prefab/SO/sahne referansları GUID üzerinden Unity'de oluşturulur; metinle rastgele GUID üretilmez.

## Geri alma ve entegrasyon kapısı

Özellik bayrakları bağımlılık sırasına uyar: bağımlılık kapalıysa tüketici açılmaz. 001–003 temel düzeltmelerdir; sonraki özellikler ayrı config kapılarıyla devre dışı kalabilir. Flag kapalıyken mevcut seviye spawn/hasar/merge referans koşusuyla aynı sonuç aranır. Kayıt göçü sonrası eski build'e dönmek doğrudan desteklenmez; yayın öncesi yedek profiller ve ileri düzeltme planı gerekir.
