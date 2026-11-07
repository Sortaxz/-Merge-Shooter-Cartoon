# GAME ANALYSIS

## Yönetmen değerlendirmesi
Oyunun en güçlü fikri, aynı kuleyi hem birleştirme malzemesi hem de bir koridorun yaşamasını sağlayan savunma birimi olarak kullanmasıdır. Birleştirmek ateş gücünü yoğunlaştırırken koridor kapsamasını azaltır. Geliştirme ekseni bu kararın anlaşılır, adil ve farklı çözümlere açık olmasıdır. Açık dünya, üretim ağacı veya çok sayıda para birimi bu çekirdeğe hizmet etmiyor.

Kaynak, tamamlanmış kampanyadan çok oyun çekirdeği ve servis altyapısı gösteriyor. Seviye seçme, dalga üretme ve eş tier birleştirme var; tam kazanma/kaybetme/sonuç/ödül akışı bulunmadı. Önce bu döngü kapatılmalı; ardından karar ve düşman çeşitliliği eklenmeli.

## Doğrulanmış envanter
| Alan | Kaynak ve gözlem | Tasarıma etkisi |
|---|---|---|
| Motor | `ProjectSettings/ProjectVersion.txt`: Unity 6000.4.7 f 1; manifest: uGUI, Newtonsoft, 2 D paketi | Canvas/RectTransform düzeni korunmalı |
| Tür / konsept | `GameManager`, `TowerMovementController`, `TowerCombatController`: taşı, birleştir, doğrusal ateş | Altı koridorlu gerçek zamanlı merge savunma |
| Temel amaç | Düşmanları öldürmek ve aktif savunma slotlarını korumak; terminal sonuç sistemi kaynakta bulunmadı | Resmî zafer ve yenilgi kuralları gerekli |
| Oyuncu | Kontrol edilen avatar yok; kuleler sürükleniyor | Savunma komutanı rolü bir tasarım yorumu; tanımlı hikâye değil |
| Döngü | `GameManager.Start`: seviye seç → kule üret → gecikmeli düşman üret; yerleştir/birleştir/savaş | Hazırlık ve sonuç katmanı eksik |
| Merge | `TowerMovementController.CanMergeWith` eş tier kontrolü; `GameManager.MergeTowers` tier+1 oluşturuyor | Merge yeniden önerilmiyor; güvenli işlem ve önizleme öneriliyor |
| Kuleler | 10 kule SO ve 10 prefab; `TowerData`: tier, can, zırh, hasar, isabet, şarjör, reload, upgrade | Ad farklılığı özel sınıf yeteneği kanıtı değil |
| Düşmanlar / NPC | 10 düşman SO ve prefab; health/movement/combat/visual facade; konuşan NPC veya ilişkiler bulunmadı | Taktik rol çeşitliliği fırsatı |
| Savaş | Işın geometrisi ve koridor kontrolü; en yakın geçerli hedef; iskalama/reload mevcut | Menzil istatistiği ile ışın boyunun etkisi ayrıca doğrulanmalı |
| Hasar | Düşman: blok ardından max(1, ham-zırh); kule: max(1, ham-zırh) | Çift rastgelelik adalet algısı riski |
| AI | `EnemyMovementController`: yol üstünden aşağı hareket, yol sonunda duruş; combat: kuleye saldırı | Grup koordinasyonu ve fazlı boss doğrulanmadı |
| Durum etkisi | `EnemyMovementController.ApplySlow` mevcut | Temel yavaşlatma altyapısı yeni özellik sayılmadı |
| Hat kaybı | Boş slotta yol sonuna ulaşma slotu anında kapatıyor; kule ölümü de slotu kapatıyor | Onarım yalnızca yeni sınırlı kurtarma kuralı olarak ele alındı |
| Harita | Tek sahne `Assets/Scenes/Trail.unity`: EnemyRoads_0..5, ActiveTowersBG, MergeGrid, Canvas | Açık dünya veya on oynanabilir biyom kanıtı yok |
| Seviye | `GameplayData_Level01.asset`–`10.asset` ve LevelDatabase var; LevelManager indeks/isim seçiyor | On fiziksel varlık; yüz seviye oynanabilir denemez |
| Dünya / hikâye | `LEVELS_100_DESIGN_PLAN.md`: on bölüm ve boss adları; master JSON ve importer var | Biyom/hikâye/boss davranışları tasarım niyeti; uygulama kanıtı değil |
| Görev / aktivite | Savaş ve üretim dışında görev çalışma sistemi bulunmadı | Ustalık ve koşullu meydan okumalar uygun |
| Eşya / envanter | `PlayerData.Towers`, `PurchasedItems` modelleri var | Çalışan envanter, ticaret veya crafting olarak sayılmadı |
| Gelişim | Tier merge ve `TowerUpgradeController` stat yükseltmesi mevcut; LevelManager.NextLevel veri seçiyor | Kalıcı kampanya kilitleri ve sonuçtan ilerleme yeni |
| Ekonomi | EnemyData ödül alanları; EnemyVisualController ölümde yalnızca log; Currency/Gems veri alanları | Kazanma-harcama bağlı değil. TryUpgrade maliyet tahsil etmiyor |
| UI/UX | UIManager/UIScreen ve enum SignIn, MainMenu, GamePlay, Upgrade, Settings, Shop; sahnede pencereler var | Panel ve düğme varlığı çalışan mağaza kanıtı değil |
| Görsel | TowerBeamEffect, BulletStream shader/materyal; EnemyVisualController ölüm ve can geri bildirimi | Mevcut efektleri yenisiymiş gibi önermeden okunurluk artırılmalı |
| Ses / animasyon | Oyun scriptlerinde AudioSource/PlayOneShot çağrısı bulunmadı; wav/mp 3/ogg/anim/controller envanteri sonuç vermedi | Çalışan ses miksini doğrulayamıyoruz; kodla görsel animasyon var |
| Kimlik | AuthenticationManager, FirebaseAuthenticationService, misafir giriş UI'sı | Canlı servis kurulumu doğrulanmadı |
| Kayıt | JSON/AES/disk/bulut, generic save, migration altyapısı | Tahta, dalga ve kampanya DTO'su henüz yok |
| Multiplayer | Manifest'te Multiplayer Center; gameplay ağ otoritesi, RPC veya oturum kodu bulunmadı | Gerçek zamanlı co-op hazır değil |
| Tekrar oynama | Sabit listeler ve round-robin lane; iskalama/blok rastgele | Rastgelelik stratejik çeşitlilikle aynı şey değil |

## Teknik riskler ve kanıtları
1. `GameManager.LoadLevel` yalnızca SetLevelByNumber çağırır. Veri atamak, eski turu temizlemek ve yeni tur başlatmak değildir.
2. `OnAllEnemiesSpawned` bütün düşmanların öldüğü anlamına gelmez. Zafer üretim tamamlandı VE canlı düşman sıfır koşuluna dayanmalı.
3. `MergeTowers` eski kuleleri yeni kule oluşmadan Destroy eder; kendi içinde eş tier ve üst tier sınır kontrolü yok. UI kontrolü dış çağrıları korumaz. Başarısız fabrika üretiminde iki kule kaybı statik olarak olasıdır; canlı hata yeniden üretilmedi.
4. `CreateEnemyAtIndex`: lane = index % enemyRoads.Count. SpawnPosition alanı bu akışta açık lane tasarımının yerine geçmiyor.
5. Coroutine SpawnDelay'i mutlak hedef zaman olarak okuyor. Seviye 1'de 1, 2.5, 2.5, 2.5 değerleri son üç düşmanı aynı hedef zamana taşıyabilir. Eski “aralık” anlatımıyla kod farklı.
6. `CloudSyncStorage.ReadAsync` revizyon kıyaslamadan bulutu yerelin üstüne yazıyor. `DefaultSaveSystem.LoadAsync` önce yerel Exists kontrolü yapıyor; yeni cihazda yalnız bulutta olan kayıt erken dönüşle atlanabilir.
7. SaveManager.Start asenkron; CurrentPlayerData erken erişime hazır olmayabilir. OnQuit tamamlanma garantisi değildir. Bozuk yüklemeden sessiz yeni profil üretmek ilerleme kaybını gizler.
8. `TowerData.Clone` MemberwiseClone yapar: iç UpgradeData paylaşılabilir. Çalışma zamanı modifikasyonları kaynak SO'ya yazılmamalı.
9. EditorBuildSettings sahne listesi boş. Cihaz testinden önce Trail'in build'e eklenmesi gerekir; bu çalışmada ayar değiştirilmedi.
10. Sahne içinde ActiveSlot_3 (1) gibi adlar var. Lane eşlemesi isim varsayımıyla değil doğrulanmış açık sıra/referansla yönetilmeli.

## Oyuncu deneyimi ve üretim belirsizlikleri
Birleştirme sırasında hat boşalması, reload anında zayıflık ve geri döndürülemez slot kaybı oyuna doğal gerilim kazandırıyor. Tehdit gösterilmezse aynı kurallar haksız hissettirebilir. Bu hipotez kullanıcı testi gerektirir.

Seviye 1 iki kule ve dört düşman içeriyor; altı hattı başlangıçtan doldurmak mümkün değil. Önerilen standart zafer en az bir hattın kalmasıdır; kusursuz savunma isteğe bağlı ustalık hedefidir. Bu, mevcut resmî kural diye sunulmayan yeni tasarım kararıdır.

Mobil/portrait ve kısa oturum yaklaşımı Canvas düzeninden çıkarılan varsayımdır. Hedef cihaz, oyuncu kitlesi, ekip kapasitesi, yayın tarihi ve gelir modeli koddan bilinemez. Başlangıç kapsamı çevrimdışı tek oyunculu; zorunlu günlük giriş veya yeni satış sistemi yok.

## İnceleme sınırları
Game, Data, Editor, UI, Authentication ve SaveSystem kodları; Trail YAML; seviye/kule/düşman SO içerikleri; prefab envanteri; paket ve build ayarları; README, BALANCE_README, GELISTIRMELER, durum raporu ve 100 seviye planı incelendi. Doküman iddiaları çalışan koddan ayrı tutuldu. Play Mode, gerçek cihaz, sahne ekran görüntüsü ve Firebase testi yapılmadı; görsel kalite ve hissiyat hakkında kesin hüküm verilmez.
