# Merge Shooter Cartoon — üretim ve yayın planı

> **Birleşik Ana Plan Bağlantısı (8 Aralık 2026):** Bu klasördeki içerik, ekonomi, ticari deney ve 16 maddelik QA/yayın kapıları [`YOL_HARITASI_VE_BUYUME_PLANI.md`](../../YOL_HARITASI_VE_BUYUME_PLANI.md) tek yürütme planına bağlanmıştır (özellikle **Faz 3 Adım 14, 16–18**, **Faz 4 Adım 19**, **Faz 5 Adım 24, 26** ve **Faz 6 Adım 29–32**). Çekirdek teknik temel (`B01–B16` altyapısı, `RunGold/MetaGold`, `Trail` build sahnesi) **Faz 0–1 (Adım 1–8)** ile tamamlanmıştır; bu klasördeki yayın kabul testleri henüz **Yapılmadı**.

16 Kasım 2026. Bu plan aşağıdaki çalışma belgelerinin giriş noktasıdır. **K** kaynak/veri, **S** Trail sahnesinde seri bağlantı veya o bağlantıdan izlenebilen çağrı, **O** oynanmış ve kayıt altına alınmış doğrulama. Bu teslimde O yok. Aşağıdaki ürün sayıları **varsayım**, mevcut varlık adetleri **dosya tespiti**.

- [Durum ve gündelik oyun deneyimi](#durum)
- [On bölümün şartnamesi ve kazanılabilirlik](Icerik.md)
- [İlerleme, ekonomi ve geri dönüş](Ekonomi.md)
- [İş sırası ve eski yol haritası eşlemesi](Isler.md)
- [Doğrulama ve yayın kabulü](Test.md)
- [Ticari deneyler ve ölçüm](Ticari.md)

## Durum

Çalışma kopyasında önceden değiştirilmiş BulletStreamMaterial, düşman atışı/mermisi ve kabul testi dosyaları incelendi. Özellikle mermi davranışı bu değişikliklere bağlı olabilir. [Önceki keşif](../GameDiscovery-2026-11-05/01_GAME_ANALYSIS.md), [durum raporu](../../PROJE_DURUM_VE_GELISTIRME_RAPORU.md) ve [barikat planı](../Merge_Shooter_Barikat_Plani.md) arka plan olarak kullanılmalı.

| Sistem / bugün | Kanıt ve durum | Açık / oyuncu etkisi |
|---|---|---|
| Editör girişinde seviye 1 seçimi, 5 sn hazırlık ve otomatik savaş | S, [Trail](../../Assets/Scenes/Trail.unity) currentLevelNumber=1, 6 yol ve 6 aktif slot, 12 grid referansı; [GameManager](../../Assets/Scripts/Game/GameManager.cs) Start → SpawnFromGameplayData | Başlama profil ve oyuncunun hazır oluşuyla eşgüdümlü değil; öğretim sırasında süre akar. |
| Taşıma, eş tier merge ve otomatik ateş | S, GameManager.MergeTowers ve [TowerMovementController](../../Assets/Scripts/Game/TowerMovementController.cs), [TowerCombatController](../../Assets/Scripts/Game/TowerCombatController.cs) | Yeni kule üretimi öncesinde eskilerin kaldırılması başarısız üretimde kayıp riski; sürüklemede ateşin kesilmesi küçük ekranda pahalı hataya dönüşebilir. |
| Düşman yürür, atış yapabilir, boş hattı kapatır | S, [EnemyMovementController](../../Assets/Scripts/Game/EnemyMovementController.cs), [EnemyCombatController](../../Assets/Scripts/Game/EnemyCombatController.cs), [EnemyProjectile](../../Assets/Scripts/Game/EnemyProjectile.cs) | İsabet, menzil, hareket ve havuz dönüşü çalışma kopyasında yeniden test gerektirir; test varlığı başarı kanıtı sayılmaz. |
| Hat yıkımı ve yenilgi | S, GameManager.DestroyActiveSlot → TriggerDefeat ve OnDefeat; kabul testinde ilk beş/altıncı hat | 5 Kasım analizindeki terminal sonuç yok ifadesi artık kısmen eski. Zafer, tek sonuç ekranı, ödül, tekrar ve sonraki tur zinciri açık. LoadLevel veri seçiyor. |
| On tanımlı seviye, sıra bazlı düşman yolu | S, [LevelDatabase](../../Assets/Resources/ScriptableObjects/LevelDatabase.asset), [LevelManager](../../Assets/Scripts/Game/LevelManager.cs), GameManager.CreateEnemyAtIndex | Yol index mod 6, zaman mutlak. Master belgenin aralık ve boss anlatımı koddan ayrı. Planlanan 100 bölümün yalnız ilk 10 varlığı mevcut, kimlikler 05–10 arasında master tablodan farklı. |
| İstatistik yükseltme ve ödül alanları | K, [TowerUpgradeController](../../Assets/Scripts/Game/TowerUpgradeController.cs), [EnemyVisualController](../../Assets/Scripts/Game/EnemyVisualController.cs), [profil modelleri](../../Assets/Scripts/SaveSystem/Models/DataModels.cs) | Ücret tahsili ve profil ödülü zinciri yok; düşman ölümünü ödeme kaynağı yapmak tekrarlanabilir açık yaratır. |
| Menü/ayar/mağaza panelleri ve misafir düğmesi | S panel/misafir bağlantısı, [UIManager](../../Assets/Scripts/UI/UIManager.cs), [AuthenticationUIController](../../Assets/Scripts/Authentication/UI/AuthenticationUIController.cs); Trail’de OnGuestLoginClicked seri çağrı | Panel varlığıyla mağaza, sosyal giriş ve ürün gezinmesi doğrulanamaz. Birinci açılış ağdan bağımsız olmalı. |
| Yerel kayıt, AES, JSON, bulut sarmalayıcı ve duraklatma yazımı | K, [SaveManager](../../Assets/Scripts/SaveSystem/Manager/SaveManager.cs), [DefaultSaveSystem](../../Assets/Scripts/SaveSystem/Core/DefaultSaveSystem.cs), [CloudSyncStorage](../../Assets/Scripts/SaveSystem/Storage/CloudSyncStorage.cs) | Hazır olma yarışı, yerel Exists ön kapısı, eski bulutun yereli ezmesi ve ağ sırasında kapanış riski; kampanya işlemi ve geri kazanım ayrı tamamlanmalı. |
| Çizgi film görselleri ve savaş efektleri | K/S, Assets dosya listesinde 496 PNG, 21 prefab, bir TTF; [TowerBeamEffect](../../Assets/Scripts/Game/TowerBeamEffect.cs) ve Trail | Oynarken okunurluk ve lisans zinciri açık. WAV/MP3/OGG bulunmadı; oyun sesi/miks doğrulaması yok. |
| Editör kabul testi ve cihaz yayını | K, [14 kabul testi](../../Assets/Scripts/Game/Editor/MergeShooterAcceptanceTests.cs), Unity 6000.4.7f1; [BuildSettings](../../ProjectSettings/EditorBuildSettings.asset) boş | Sahneden APK/AAB giriş noktası doğrulanamaz; Android cihaz koşusu, imzalı paket ve mağaza kaydı kanıtı yok. 1080×1920 referans dikey tasarımı destekliyor, yön ayarı ayrıca sabitlenmeli. |

## Ürün vizyonu

İnceleme sürerken çalışma kopyasına [CurrencyManager](../../Assets/Scripts/Game/CurrencyManager.cs), EnemyData ödül alanı düzenlemeleri, Loot görselleri ve EnemyDissolve shader’ı eklendi. CurrencyManager kaynakta (**K**) altın/elmas kazanım ve harcama API’si, 100/10 fallback ve PlayerPrefs/profil yazımı sağlıyor. Sonraki çalışma kopyasında RewardVFXManager altın ve elmas API’lerini çağırıyor, CurrencyUIController altın değişimini dinliyor. Trail üzerinden seri bağlantı ile ölümden kalıcı kayda kadar teslim zinciri doğrulanmadı. Animasyon bitimine bağlı teslim tur kapanışında ödül kaybına yol açabilir. Erken fallback ile profil hazır olma yarışı ve hesaplar arası bakiye sızıntısı riski #2’de kapatılmalı. Görseller için sahne kullanımı ve lisans kontrolü bekliyor.

Dikey Android, çevrimdışı tek oyunculu, 1–2 dakikalık gerçek zamanlı kule savunması. İlk hedef kısa bulmaca ve savunma oyunlarını seven dokunmatik oyuncular. Kule hem bir hattın savunması hem daha güçlü bir kulenin girdisi. Döngü tehdit sırasını oku → hatları seç → taşı veya birleştir → bekleyen hattı kurtar → sonucu gör → ikmal ya da ustalık hedefi seç. Altı hatlı tek arena, on ana bölüm, bir mini boss, bir boss, üç ustalık kartı, üç sabit meydan okuma ve tek kozmetik teklif hipotezi. Ücretsiz oyuncu tüm oynanışa ulaşır.

| An | Oyuncu eylemi ve öğrendiği beceri | Yeni karar / geri dönüş |
|---|---|---|
| 0–15 sn | Misafir devamı, L01 tehdit şeridi, kulenin parmakla yerleştirilmesi; ilk hazır düğmesi oyuncuda | İlk hedefi iki kule arasında paylaştırır. |
| 15–60 sn | Boş hattın uyarısını ve ateşin durduğu sürükleme anını görür | Kuleyi yerinde tutma veya yaklaşan hatta kaydırma. |
| İlk zafer | Hat sayısı, kaçan tehdit, +30 altın ve sonraki bölüm | L02 ile ilk merge ve hasar yoğunlaştırma. |
| İlk yatırım | L02 zaferiyle toplam 65 altın; 60 altınlık ikmal kiti açılır | Sonraki turda onarım hakkı veya 80 altınlık diğer aracı biriktirme. |
| İlk hafta | 4–6 oturumda kampanya, L03 sonrası ustalık ve L05 sonrası sabit meydan okuma | İki çözüm deneyip önceki sonucu aşma. |
| Kampanya ortası | L05–06 mini boss teleğrafı, sol/sağ gecikmeli baskın | Eş zamanlı hat kapsamasıyla ağır tek hedef arasında seçim. |
| Final | L10 üç aşamalı tehdit, zayıflık penceresi, sonuç arşivi | Kazanmak ile daha fazla hat korumak için farklı yerleşim. |
| Final sonrası | Üç sabit varyant ve üç ustalık hedefi, kişisel en iyi kayıtlar | Serbest tekrar, kozmetik koleksiyon ve gelecekteki bölümler. |

## Karar ve sıra

İlk üç iş sırasıyla cihaz ve savaş taban koşusu, profil/tur yaşam döngüsü, ortak zaman çizelgesi. Ayrıntılar [iş listesinde](Isler.md). Android önceliği, 10 bölüm sınırı, altınla taktik araç açılması, bağlantısız misafir ve gerçek para satışının güvenli ödeme kapısına bağlanması çalışma varsayımları. Birlikte kararlaştırılacaklar hedef cihaz altı ve yayın ülkeleri, bölüm sayısı/içerik bütçesi, kozmetik üretim kapasitesi ve bulutun hangi sürümde etkinleşeceği. iOS eklenirse cihaz, mağaza, geri yükleme ve sahiplik testleri genişler. Bulut erken açılırsa B01–B04 ve hesap bölme kapıları üretime girer. Dört haftalık içerik kapasitesi doğrulanana kadar seyrek, elle küratörlü güncelleme planlanır.

