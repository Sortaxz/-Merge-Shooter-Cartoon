# GAME BALANCING PLAN

Tüm rakamlar başlangıç tasarım değeridir; ölçülmüş oyuncu etkisi değildir. Önce mevcut 10 seviye için kazanan referans koşu ve temel performans kaydı çıkarılır. Master 100 planının iddia ettiği zorluk, canlı kanıt yerine kullanılamaz.

## Hesap modeli

Sürekli ateş yaklaşık sürdürülebilir DPS:

`DPS ≈ n × E[max(1,D−A)] × (1−miss) × (1−block) / ((n−1)/f + reload)`

n şarjör, f saniyedeki atış, D ham hasar, A etkin zırh. İlk atış gecikmesi, hedef değiştirme, ışın dışında kalma ve coroutine kare gecikmesi bu tahminde yok; gerçek replay ölçümü esastır. Slot imhası sadece DPS değil düşmanın yol sonunda kule bulup bulmamasına bağlıdır. Yol varış süresi yerel road uzunluğu / (MoveSpeed×speedMultiplier) ile yaklaşık hesaplanır; Canvas birimi dünya metresi değildir.

Örnek: TowerData_01 D 12,f 1,n 8,reload 2.2,miss%15; EnemyData_01 HP 60,zırh 0,block 0. Kesintisiz tek hedefte yaklaşık sürdürülebilir 8×12×0.85/(7+2.2)=8.87 DPS. Bu, seviye 1 kesin kazanılır demek değildir; koridor dağılımı ve taşıma bunu değiştirir. İskalama+block bağımsızsa iki ayrı belirsizlik çarpılır; oyuncu geri bildiriminde blok ve ıskalama ayırt edilmelidir.

## Özellik başına etki haritası

| ID | Zorluk / mevcut mekanik | Ödül ve ekonomi | İlerleme hızı | Motivasyon / süre |
|---|---|---|---|---|
| 001 | Kurallar açık, stat aynı;≥1 hat zafer | 004 öncesi para yok | Gerçek kilit açılma başlar | Hedef/retry, hazırlık süresiz |
| 002 | Bilgi sayesinde hata azalabilir | Kaynak çarpanı yok | Öğrenme hızlanabilir | Önceden düşünme, menü süresi az |
| 003 | Hatalı kayıp kalkar; merge taze can/ammo korunur | Ücretsiz yeni ödül yok | Teknik engel azalır | Güven ve ilk hamle öğrenimi |
| 004 | İkmal saha gücünü artırır | Öldürme→Supply, zafer→Gold; Gold kozmetik | Saha çözüm sayısı artar | Harcama kararı; menü etkileşimi<20 sn hedef |
| 005 | Salvo ağır hedefe fırsat, hızlıya nişan bedeli | Mermi/ödül üretmez | Kalıcı güç yok | Zamanlama; savaş süresini ölç |
| 006 | Koruma öncelik hedefi yaratır | Temel ödül aynı | Öğrenme eşiği var | Ham HP yerine taktik çeşitlilik |
| 007 | Doktrin davranışa bonus/bedel verir | Ödül çarpanı yok | Run gücü sınırlı | Farklı çözüm; seçim≤15 sn hedef |
| 008 | Bir defalık kurtarma zorluğu azaltır | 2 tier≥2 kule+30 Supply sink | Sadece özel görev | Geri dönüş anı; kanal 2 sn |
| 009 | Kaçış ve zayıflık penceresi | Mevcut ödül; para şişirmesi yok | Boss öğrenimi | Gerilim, tek pattern okunurluğu |
| 010 | Rozet isteğe bağlı zorluk | Gold 100/150 kozmetik sink | Yatay ilerleme | Tekrar çözüm; zorunlu grind yok |
| 011 | Rota/taşınanSupply yeni bütçe | Final 60 Gold,Supplycarry≤50 | Kampanyayı atlatmaz |8–12 dk hedef, seed paylaşımı |
| 012 | Echo küçük hücum, boş slotu korumaz | Normal tek kill ödeme | Kalıcı güç yok | İmza ritim, kavram yükü riski |

## Ekonomi başlangıç bütçesi

004 zafer formülü 20+5×sağlamHat, ilk zafer ek 30. Standart minimum 1 hatta ilk zafer 55, tekrar 25;6 hatta ilk 80,tekrar 50. İki kozmetik 100/150 maliyetli; başlangıçta en az birkaç farklı zaferle ulaşılır. Bu süre ölçülür; hedef kozmetiğe erişmek için zorunlu aynı seviyeyi tekrar tekrar farm etmek değildir. Fiyatı artırmak için düşman statını veya gereksiz oturum süresini artırma.

Supply başlangıç 0; düşman GoldReward alanı session kazanımıdır, aynı ödül hem Supply hem Gold'a yazılmaz. Seviye yükseldikçe düşman ödülleri ve mevcut upgrade cost birlikte grafiğe alınır. İlk anlamlı upgrade'e ulaşma anı hedef savaşın%25–50'si; hiç ulaşılamayan config veya her kuleyi hemen maks yapan akış hata kabul edilir. Bu pencere mevcut configlerle sağlanamıyorsa seviye başına yeni EconomyConfig fiyat override'ı yerine önce gerçek maliyet configlerini tasarım onayıyla düzenle ve değişikliği kaydet.

Merge sonucunda upgrade kaybı fırsat maliyetidir; UI'da açık olmasına rağmen oyuncuların çoğu bunu ceza hissediyorsa stat taşıma gibi ikinci sistem eklemek yerine ilk prototipte saha upgrade maliyetini azalt veya merge öncesi uygun zamanı daha iyi göster. Otomatik iade enflasyon/işlem istismarı yaratabileceği için V 1'de yok.

## Kombinasyon sınırları

- Salvo 1.5×Gezici 1.2×BossExposed 1.5 =2.7 ham ilk vuruş. Bu üst durum test edilir; kalıcı temel Damage'a yazılmaz. Aşırı boss patlaması olursa önce zayıflık veya ilk atış katsayısı küçültülür, boss HP sınırsız büyütülmez.
- Mevzi reload×0.85 yalnız devam eden slot süresiyle; ücretli upgrade dolumu cooldown atlatma değil gerçek kaynak harcamasıdır. Sıfır bedelli config kampanyada yasaktır.
- Escort +6 tek bonus; iki kaynak aynı hedefte+12 olmaz. Bossu korumaz. İlk tanıtımın efektif dayanıklılık bütçesi baseline+%15 sınırında tutulur.
- Recovery 1 hak ve kaynak maliyeti; son hat kaybını geri almaz. İptal kaynak üretmez. Kullanım oranı yüksek diye otomatik bedel artırma; neden kaybedildiği incelenir.
- Echo kaynak damage×0.5; salvo/doktrin bonuslarını miras almaz, charge üretemez. Ortalama ek DPS≤%10; aşılırsa charge ihtiyacı veya katsayı yeniden test edilir.

## Ölçüm ve test tasarımı

Yeni, yalnız yerel geliştirme/QA kaydı önerisi: sessionId,levelId,configVersion,simulationStep,eventType,laneId,entityId,mode,mergeCount,supplyBefore/After,result. Kişisel veri ve otomatik dış analiz gönderimi yok. Gerekirse `Assets/Scripts/Game/Diagnostics/BattleTraceRecorder.cs` Phase 6'da oluşturulur; bu dosya bugün mevcut değildir.

İlk temel test 5 yeni oyuncu, ardından doktrin/kondansatör gibi kavramlarda 8 oyuncu. Küçük örneklem istatistiksel ürün kanıtı değildir; anlaşılmayan kuralı tespit eder. Her özellik için aynı config/schedule ile açık-kapalı karşılaştırma yapılır. RNG sabitlenene kadar aynı kayıtlı rastgele dizi test adapterıyla verilir.

Ölçümler: ilk geçerli taşıma/merge süresi; ilk slot kaybı öncesi farkındalık; ölüm nedenini anlatabilme; tur süresi; retry seçimi; mode/doktrin seçimi; ekonomik işlem hatası; kazanan alternatif çözüm sayısı. Geri dönüş/retention için gerçek dağıtım verisi olmadan artış yüzdesi vaat edilmez.

## Karar kapıları

002 uyarısı anlaşılmazsa önce görünürlük; daha fazla düşman zayıflatma değil.005 mod seçimi%20–80 dışında kalırsa iki moda uygun schedule ve kurallar incelenir.007 bonus kazanmayı baseline'a göre+15 puan üstüne taşıyorsa sidegrade yeniden tasarlanır.0095 kişiden≥4 mekanik açıklayamıyorsa pattern yayınlanmaz.0128 kişiden≥6 slotun hâlâ boş olduğunu açıklayamıyorsa kapalı kalır. Her yayınlanan kritik savaşta en az 2 farklı kazanan savunma çözümü aranır; tek doğru hamleye indirgenen içerik azaltılır.
