# Merge Shooter Cartoon Barikat Tasarımı ve Uygulama Planı

> **Birleşik Ana Plan Bağlantısı (8 Aralık 2026):** Bu şartname [`YOL_HARITASI_VE_BUYUME_PLANI.md`](../YOL_HARITASI_VE_BUYUME_PLANI.md) içinde **Faz 3 — Adım 15** kapsamına entegre edilmiştir. **Durum:** **Yapılmadı** (Adım 15 sırası geldiğinde bu dokümandaki `B01–B06` ve `T01–T13` kuralları esas alınarak uygulanacaktır).

13 Kasım 2026 · İlk takviye prototipi

Barikat, savaş sırasında bir koridorda kısa süre kazanmak için kullanılır. Örneğin oyuncu, kuleyi birleştirmek veya komşu koridora taşımak için Barikatı devreye alabilir. Özellik fikri onaylandı. Aşağıdaki süre, kullanım hakkı ve kapsam ilk deneme için seçilmiş ayarlanabilir tasarım varsayımlarıdır.

## 1 Oyuncu deneyimi ve kurallar

- **B01 Kullanım hakkı.** Trail sahnesindeki birinci bölümde her deneme 1 kullanımla başlar. Hazırlıkta Barikat simgesi ve hak sayısı görünür. İlk sürümde tek takviye Barikat olduğu için başlangıç hakkı otomatik verilir. Savaş başlayınca kullanılabilir. Deneme boyunca hak yenilenmez. Yeniden deneme yeni bir hak verir.
- **B02 Hedef seçimi.** Oyuncu Barikat düğmesine basar, ardından altı koridordan geçerli olan birine tıklar veya dokunur. Ayakta, etkin ve geçerli indeksli koridor hedef olabilir. Koridorda kule veya düşman bulunması şart değildir. Kaybedilmiş koridor hedeflenemez. Düğmeye tekrar basmak veya İptal düğmesi seçimi kapatır. Geçersiz seçim hakkı harcamaz. Seçim sırasında savaş normal hızda sürer.
- **B03 Etki.** Geçerli seçim, hakkı tek seferde tüketir ve koridoru 3 oyun saniyesi boyunca korur. Koridordaki yaşayan düşmanlar normal ilerlemeyi ve yeni saldırıları durdurur. Süre içinde o koridora gelen düşmanlar kalan süre boyunca aynı etkiyi alır. Üretim zamanlaması ilerlemeye devam eder. Süre bitiminde düşmanlar normal davranışlarına döner.
- **B04 Savaş sınırları.** Kuleler normal şekilde hedef alıp ateş eder. Düşmanlar hasar ve mevcut vuruş etkilerini alabilir. Önceden atılmış mermiler normal akışını sürdürür. Barikat hasar vermez ve kapalı koridoru açmaz. Koridor kaybı, yıldız ve bölüm sonucu kuralları ana oyun akışı tarafından değerlendirilir.
- **B05 Geri bildirim.** Düğme hazır, hedef seçiliyor ve hak kullanıldı durumlarını gösterir. Geçerli hedefler ince bir çerçeveyle belirtilir. Etkin koridorda ikon ve kalan süre görünür. Rengin yanında ikon veya metin kullanılır. Hedef seçimi kapanınca koridor katmanı kule sürükleme girişini engellemez. Bir kule sürükleniyorsa Barikat seçimi başlayamaz.
- **B06 Temizlik.** Koridor kaybı, bölüm sonu, yeniden deneme, sahne değişimi ve bileşenin devre dışı kalması seçim ve görselleri temizler. Etkiyi kaldırırken yalnızca Barikatın kendi engeli kaldırılır. Kaybedilen koridor için hak geri verilmez. Duraklatma varsa Barikat süresi savaş saatiyle birlikte durur.

### Hedef seçimi ve sahne içi görsel

- Fare ve dokunma aynı doğrulama yolunu kullanır. Seçim katmanı sadece hedefleme sırasında tıklamayı alır. Geçerli hedefler belirgin bir çerçeveyle işaretlenir. Onay, iptal ve evre çıkışında katman kapanır. Barikat etkin kaldığı sürece kule taşıma ve birleştirme devam eder.
- Seçilen koridora CraftPix Merge Shooter Cartoon çizim tarzına uygun ahşap veya metal destekli bir engel yerleştirilir. Koridorun mevcut ölçüleri ve yuva konumları korunur. Görsel engel dekoratif katmanda durur. Fizik çarpışmaları ve kule girişini etkilemez.
- Etki, başarılı hedef onayı anında başlar. Kısa yerleşme animasyonu ve ses bunu bildirir. Etkinlik boyunca ikon ve süre görünür. Son oyun saniyesinde kısa bir görsel uyarı, süre sonunda kısa bir kaybolma animasyonu oynar. Görselin çıkış animasyonu etki süresini uzatmaz. Mobilde sınırlı efekt ve mevcut sanat varlıkları tercih edilir.
- İlk kullanım için kısa bir görsel yönlendirme değerlendirilebilir. Hazırlıkta hak sayısı, savaşta hazır veya kullanıldı durumu ikon ve kısa metinle okunur.

## 2 Unity entegrasyonu

### Mevcut dayanaklar

- `Assets/Scripts/Game/GameManager.cs` zaten hazırlık ve savaş evrelerini, `IsInCombat`, `OnPhaseChanged`, `OnDefeat`, `OnEnemySpawned`, `GetEnemiesInLane` ve koridor kaybı takibini sağlıyor. Bu akışı bölüm ve koridor durumunun kaynağı olarak kullan.
- `Assets/Scripts/Game/EnemyMovementController.cs` normal hareketi, geri itmeyi, sersemletmeyi ve yavaşlatmayı yürütüyor. `Assets/Scripts/Game/EnemyCombatController.cs` saldırı ve koridorla karşılaşma davranışını yürütüyor. Var olan sersemletme ayrı bir zamanlayıcıyla çalışıyor. Barikat için onun süresini değiştirmek, üst üste gelen etkilerin birbirini erken bitirmesine yol açabilir.
- `Assets/Scripts/Game/TowerMovementController.cs` kule girişini ve sürükleme durumunu yönetiyor. `Assets/Scenes/Trail.unity` ilk bölüm ve mevcut oyun arayüzü için entegrasyon noktasıdır.

### Uygulama adımları

1. Mevcut başlangıç, tekrar deneme ve evre geçişlerini incele. Barikatın hak ve süre durumunu sahneye bağlı bir bileşende tut. İlk deneme için Inspector üzerinden süre ve bölüm kapsamı ayarlanabilsin. Sahne kurulumu diğer bölümlerde özelliği pasif bırakabilsin.
2. Tek bir etkinleştirme yolunda savaş evresini, sürükleme durumunu, hakkı ve koridorun geçerliliğini yeniden doğrula. Geçerli işlemde aynı karede hakkı tüket ve bitiş zamanını kaydet. Geçersiz veya yinelenen giriş hiçbir kaynak tüketmesin.
3. Seçilen koridordaki mevcut yaşayan düşmanları var olan koridor sorgusuyla al. Yeni düşmanları üretim olayından, atandıkları gerçek koridor üzerinden değerlendir. Düşmanın normal hareket ve savaş güncellemesine Barikat için bağımsız bir engel ekle. Saldırı ve koridoru kapatma yollarında aynı engeli uygula. Mevcut sersemletme, yavaşlatma, geri itme ve yeniden doldurma durumlarını kendi akışlarında tut.
4. Etkiyi ortak savaş saatiyle sonlandır. Süre bitince ve bölüm kapanınca uygulanan engelleri temizle. Ölen veya silinen nesneleri güvenle atla. Olay aboneliklerini bileşen devre dışı kalırken kaldır. Yeniden denemede önceki denemeden kalan olaylar yeni denemenin hakkını etkileyemesin.
5. Mevcut oyun arayüzüne tek düğme, seçim çerçevesi ve süre göstergesi ekle. Görseli koridor ölçülerini değiştirmeyen bir katmanda tut. Hedef seçme tıklaması kule bırakma olayına dönüşmesin. Gerekli sahne bağlantısı eksikse Barikat pasif kalsın ve normal bölüm başlatılabilsin.

İlk prototip bölüm içi bir haktır. Para, mağaza, kalıcı kayıt ve Firebase entegrasyonu sonraki tasarım kararlarına bağlıdır. Hızlı şarjör, yedek kule, takviye seçimi ekranı ve ayrı dalga sistemi bu planın sonraki aşamalarıdır.

### Durum sahipliği ve ayarlar

- Bir deneme boyunca seçilen koridor, kalan hak ve ortak bitiş zamanı Barikat bileşenine aittir. Düşmana etki aynı etkinleştirme için bir kez uygulanır. Hareket ve saldırı, aynı Barikat durumunu okur. Temizlik yalnızca o denemeye ait Barikat etkisini kaldırır. Mermi sersemletmesi, yavaşlatma ve geri itme kendi zamanlamalarını korur.
- Etkin koridordaki mevcut düşmanlar konumlarında durur. Yeni gelenler doğal üretim noktalarında kalan süreyi bekler ve koridorda birikebilir. Yapay sıralama ve konum düzeltmesi gerekmez. Etki süresince düşmanın yeni saldırıları ve koridor kaybını tetikleyen eşik değerlendirmeleri engellenir. Havada olan mermiler mevcut savaş kurallarını izler.
- Inspector varsayılanları ilk bölüm, 1 hak ve 3 oyun saniyesidir. Altı hedef mevcut sahne koridorlarından gelir. Sayıyı ikinci bir sahne ayarında tutma. Süreyi 2, 3 ve 4 saniyede dene. Başlangıç değeri 3 saniye olarak kalır. Barikat kullanılmadan da bölüm kazanılabilir olmalı. Etki bitince tehdit geri döner ve yanlış zamanlama diğer koridorları korumaz.
- Referanslar eksikse özellik pasif kalır ve eksik bağlantı raporlanır. Unity dosyalarını inceleyerek gerçek sınıf, metot ve alan adlarını kullan. Gerekli en küçük değişikliklerle üretim, saldırı, merge ve koridor kaybı sorumluluklarını koru. Derleme hatalarını gider.

## 3 Kabul testleri ve dengeleme

1. **T01 Evre ve hedef.** Hazırlıkta kullanım girişimi reddedilir. Savaşta geçerli koridor etkinleşir. İptal, kayıp koridor, sınır dışı indeks, sürükleme sırasında kullanım ve ikinci tıklama ek hak tüketmez.
2. **T02 Koridor kapsamı.** İki farklı koridora düşman yerleştir. Barikat seçilen koridordaki ilerlemeyi ve yeni saldırıyı 3 oyun saniyesi durdurur. Diğer koridor normal ilerler. Boş koridora kurulduğunda süre içinde gelen ilk düşman kalan süreyi alır.
3. **T03 Etkilerin birleşmesi.** Barikattan daha uzun süren mermi sersemletmesi Barikat bitince devam eder. Önce biten sersemletme Barikatı kaldırmaz. Yavaşlatma, geri itme, hasar ve ölüm normal işlenir. Atılmış mermi hedefe ulaşabilir.
4. **T04 Koridor sınırı.** Koridor kaybı eşiğine yakın bir düşman etki süresince yeni saldırı veya eşik değerlendirmesiyle koridoru kapatamaz. Etki bitince mevcut koridor kuralları sürer. Etki sırasında başka bir nedenle koridor kapanırsa gösterge kalkar.
5. **T05 Temizlik.** Etki sırasında duraklat, bölümü bitir veya yeniden dene. Duraklatma süreyi dondurur. Sonuç ve sahne değişimi görseli ve engelleri temizler. Yeni denemede tam 1 hak vardır. Tekrar tekrar denemek çift olay aboneliği üretmez.
6. **T06 Mevcut davranışlar.** Barikat kullanılmadan bölüm 1 üretim zamanlamasını ve koridor kaybını karşılaştır. Kule taşıma, yer değiştirme, birleşme, sürüklerken ateş kesilmesi ve yerleşince ateşe dönüşü kontrol et. Özelliğin kapalı olduğu bir bölümü başlat. Fare, dokunma ve farklı ekran oranlarında hedef katmanının yuva düzenini bozmadığını kontrol et.
7. **T07 Taktik değer.** Bir kuleyi taşırken ikinci koridorda tehdit oluştur. Oyuncu Barikatla taşıma veya merge tamamlayabilmeli. Etki bitince ikinci koridor yeniden tehdit altında kalmalı. Süreyi ilk denemelerde 2–4 saniye aralığında karşılaştır ve karar vermeye yetecek en kısa süreyi seç.

### Ek kabul testleri

- **T08 Görsel ve giriş.** Altı koridorun her birini ayrı denemede fare ve dokunmayla seç. Etki seçilen yolda görünür. Dar ve geniş ekranlarda çerçeve, engel, giriş animasyonu, son saniye uyarısı ve çıkış animasyonu yuvaları örtmez veya kaydırmaz.
- **T09 Koridor yalıtımı ve üretim.** Birden fazla koridorda eşzamanlı üretim yap. Mevcut ve yeni düşmanlar yalnızca seçilen koridorda durur. Kalan süre ortak kullanılır. Diğer koridorların hareket ve saldırı zamanlaması sürer.
- **T10 Nesne ömrü ve etkiler.** Barikat altındaki düşmanı öldür ve başka bir düşmanı sahneden kaldır. Süre sonunda hata oluşmaz. Sersemletme önce ve sonra bitecek şekilde iki deneme yap. Her etki yalnızca kendi süresi dolduğunda kalkar.
- **T11 Duraklatma ve tekrar.** Barikat etkinken duraklat ve devam et. Oyun saati dururken sayaç sabit kalır. Bölüm sonu, sahne değişimi ve yeniden denemede göstergeler ve etkiler temizlenir. Yeni deneme tek hakla başlar.
- **T12 Girdi çakışması.** Hedef seçimini iptal et, ardından kuleyi taşı ve birleştir. Barikat etkinken de aynı işlemleri tekrarla. Her giriş tek işlem üretir. Özellik kapalıyken normal oyun akışı başlangıç ölçümüyle eşleşir.
- **T13 Uzun oturum ve mobil.** Tekrar eden etkinleştirme ve yeniden denemelerde etkin nesne, abonelik ve bellek kullanımını incele. Her denemede birikim ve yinelenen geri çağrı görülmemeli. Mobilde mevcut sahneyle kare süresini karşılaştır ve cihazı, ölçümü ve gözlemi kaydet.

Her test için senaryo, beklenen sonuç, gerçek gözlem ve durumu ayrı kaydet. Durumu Geçti, Başarısız veya Çalıştırılmadı olarak yaz. Çalıştırılmadıysa nedeni belirt.

## 4 Yapay zekâya verilecek talimat

Bu Markdown dosyasını uygulama şartnamesi olarak kullan ve Barikat prototipini mevcut Unity projesinde uygula. Önce güncel GameManager, düşman kontrolcüleri ve Trail sahnesini incele. Mevcut bölüm evrelerini, koridor takibini, üretim olayını ve kule etkileşimini kullan. B01–B06 kurallarını ilk bölümde çalışır hale getir. Bir hak ve üç oyun saniyesini Inspector üzerinden ayarlanabilir ilk deneme değerleri olarak kullan. Barikat engelini mevcut sersemletmeden bağımsız yönet. Normal sürükleme, birleşme ve savaş davranışlarını koru. İlgisiz sahne ve prefab değişikliklerinden kaçın. T01–T13 senaryolarını Unity’de çalıştır ve değişen dosyaları, test sonuçlarını ve doğrulayamadığın noktaları bildir.

### Uygulama sonunda teslim raporu

1. Mevcut planda tespit edilen eksiklikler
2. Giderilen tasarım ve oynanış eksiklikleri
3. Değiştirilen Unity dosyaları
4. Yeni oluşturulan script prefab ve görseller
5. Inspector üzerinden ayarlanabilen değerler
6. Tamamlanan testler ve sonuçları
7. Henüz doğrulanamayan özellikler
8. Mevcut oyun mekanikleriyle uyumluluk değerlendirmesi
9. Mobil performans ve kullanıcı deneyimi değerlendirmesi
10. Sonraki geliştirme önerileri
