# DEVELOPMENT ROADMAP

> **Birleşik Ana Plan Bağlantısı (8 Aralık 2026):** Bu doküman 5 Kasım 2026 tarihli keşif yol haritasıdır (`NEW-FEATURE-001..012`). Tüm aktif yürütme sırası için tek kaynak [`YOL_HARITASI_VE_BUYUME_PLANI.md`](../../YOL_HARITASI_VE_BUYUME_PLANI.md) dosyasıdır:
> * `001` (tam tur/kampanya), `003` çekirdeği (güvenli merge) ve `004` tabanı (`RunGold/MetaGold`) → **Faz 1 (Adım 1, 3, 7) Tamamlandı**
> * `002` (tehdit istihbaratı), `003` önizleme, `005` (ateş disiplini), `006` (kalkan eskortu), `007` (doktrin), `008` (enkaz rölesi), `009` (boss patterni), `010` (arşiv/ustalık/kozmetik) → **Faz 2–4 (Adım 10, 13, 14, 16, 17, 19) Yapılacak**
> * `011` (sefer) & `012` (kondansatör) → **Faz 6 (Adım 32 — Opsiyonel V2)**

Bu bir uygulama planıdır; görevler henüz yapılmadı. Süreler kişi-gün; takvim haftası değildir. Her görev kendi QA'sı ve sistem README'sini içerir. İlk uygulamada mevcut kullanıcı değişiklikleri korunup kaynak kontrolünde açık başlangıç noktası alınır; bu keşifte commit/worktree oluşturulmadı.

## Phase 1: Hızlı kazanımlar ve düşük maliyetli iyileştirmeler

Önce küçük ama gerekli temel güvenilirlik işi vardır:001 bütünü ucuz bir UI işi değildir; sonuç/kayıt akışı tamamlanmadan düşük maliyetli HUD iyileştirmeleri anlamlı ölçülemez.

| Görev | Bağımlılık | Çıktı ve kapı | Paralel durumu |
|---|---|---|---|
| P 1-A Kanıt bazlı baseline /001 hazırlığı | Yok |10 seviye envanteri, kazanan referans koşular, lane eşleme, build sahne kontrolü | Sanat/UI taslağı bağımsız paralel |
| P 1-B 001 profil ve yaşam döngüsü | A |Ready/save çatışması, temiz retry, tek sonuç;9–13 gün toplam 001 | GameManager değişiklikleri tek sahip |
| P 1-C 002 schedule ve istihbarat | B API sözleşmesi | Aynı kaynak önizleme/üretim;4–6 gün | D ile mantıksal paralel; aynı dosya entegrasyonu sırayla |
| P 1-D 003 merge güvenliği/rehber | B factory/reset | Kayıpsız hata ve 2→1 commit;5–8 gün | C UI/ikon işiyle paralel |

Phase 1 toplam 18–27 kişi-gün; A ve baseline emeği 001 içinde. Kapı:20 retry,50 başarısızmerge,100 schedule testi geçti; kayıt/kampanya kapısı güvenilir. Daha erken görsel prototipler ürün davranışı olarak yayınlanmaz.

## Phase 2: Temel yeni oyun mekanikleri

| Görev | Bağımlılık | Çıktı | Paralel durumu |
|---|---|---|---|
| P 2-A 004 ikmal ve ücretli upgrade |001,003 | Tek ödeme/tahsil, fiyat kartı;7–11 gün | B tasarımı/UI ile paralel; combat entegrasyonu sıra |
| P 2-B 005 ateş disiplini |001,002 | İki anlaşılır mod, ammo istismarı 0;5–8 gün | A backend ile bağımsız modül; TowerCombat merge'i tek sahip |

Toplam 12–19 kişi-gün. Kapı: kaynak üretimi hatası 0; Sürekli baseline aynı; iki mod en az birer senaryoda anlamlı.

## Phase 3: Geniş kapsamlı oyun sistemleri

| Görev | Bağımlılık | Çıktı | Paralel durumu |
|---|---|---|---|
| P 3-A 006 eskort/modifier |001,002,005 | Grup koruması ve açık karşı hamle;6–10 gün | B veri/UI işiyle paralel |
| P 3-B 007 dalga arası doktrin |001,002,004 | Segment/Intermission, iki sidegrade;9–14 gün | A AI modülüyle paralel; ortak hasar resolver entegrasyonu sıra |

Toplam 15–24 kişi-gün. Kapı: aura sızıntısı 0; ara dalgada 0 erken zafer; doktrinler anlatılabilir. Faz sınırı özellik 005 ve 006'nın birlikte QA'sını kapsar.

## Phase 4: Derinlik ve içerik geliştirmeleri

| Görev | Bağımlılık | Çıktı | Paralel durumu |
|---|---|---|---|
| P 4-A 008 enkaz rölesi |001,002,003,004 | Sınırlı bedelli kurtarma;9–13 gün | B/C sanat+UI paralel |
| P 4-B 009 boss patterni |001,002,005,006 | Uyarı/kaçış/zayıflık;10–16 gün | A recovery modülü bağımsız, damage commit sıra |
| P 4-C 010 arşiv/ustalık/kozmetik |001,004,006 | Güçsüz kalıcı hedefler;7–11 gün | A/B controllerlarına bağımsız presenter/veri |

Toplam 26–40 kişi-gün. Kapı: her aktif ustalık hedefi için kazanan örnek; satın alma/restore idempotent; bossun hedef işareti doğru.

## Phase 5: Özgün ve yenilikçi özellikler

| Görev | Bağımlılık | Çıktı | Paralel durumu |
|---|---|---|---|
| P 5-A 011 sefer/deterministik RNG |001,002,004,007,009,010 |3 durak, sürümlü kod ve checkpoint;15–24 gün | B'nin ikon/prototip işi paralel; RNG entegrasyonu sıra |
| P 5-B 012 kondansatör deneyi |001,002,003,005,007 | Tek echo, anlaşılırlık kapısı;8–12 gün | A içerik havuzu işi paralel; combat değişikliği tek sahip |

Toplam 23–36 kişi-gün.012'nin temel prototipi 011 beklemez;011 RNG refaktörü birleşirken ortak sourceKind ve RNG kullanımı yeniden doğrulanır. Deney kapıdan geçmezse kapalı kalır;011 yayını 012'ye bağlı değildir.

## Phase 6: Optimizasyon ve son dengeleme

8–12 kişi-gün ayrıca ayrılır. Bütün 12 özelliğin açılması şart değildir; yayın kapsamına seçilen bayrak kombinasyonları test edilir.

1. Hedef cihaz/ekran yönü ve bellek bütçesi kesinleştirilir; Trail build'e eklenir. En düşük desteklenen cihazda release benzeri build ölçülür.
2. Profiler ile UI rebuild, materyal instance, GetEnemiesInLane tahsisleri, beam ve VFX maliyeti ölçülür. Yalnız ölçülen darboğaz için cache/pool/nonalloc sorgu; her düşmanı sırf varsayım için havuza taşıma.
3. Source hashleri, migration,100 seed, uzun retry, pause/kayıt kesintisi ve mod kombinasyonu regresyonu çalıştırılır.
4. Denge planındaki mod/doktrin/boss/echo sınırları ve en az 2 kazanan çözüm kontrol edilir. Gerekirse içerik azaltılır; yeni sistem eklenmez.
5. Yeni sistem README'leri ve ana kullanım rehberi gerçek son implementasyonla eşitlenir. QA kanıt tablosu doldurulur; açıkP 0/P 1 hata 0 olmadan yayın hazır sayılmaz.

## Toplam ve paralel geliştirme sınırı

Phase 1:18–27; Phase 2:12–19; Phase 3:15–24; Phase 4:26–40; Phase 5:23–36; Phase 6:8–12 → **102–158 kişi-gün**. Ayrıca%25–35 planlama rezervi tavsiye edilir. Ekip sayısı bilinmediği için takvim tarihi verilmedi.

“Paralel” sütunu gelecekteki geliştirme ekibine iş planıdır; bu analiz sırasında başka ajanlar çalıştırıldığı anlamına gelmez. Ortak GameManager/hasar/profil dosyaları için tek entegrasyon sahibi gerekir. Bağımsız UI, sanat ve saf kural testleri paralel ilerler; birbirine bağlı snapshot/ödeme değişiklikleri sırayla entegre edilir.
