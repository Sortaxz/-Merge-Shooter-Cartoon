# 🗺️ 100 Seviyelik Kapsamlı Oyun Dengeleme ve Seviye Tasarım Planı (Master 100-Level Design Plan)

> **Birleşik Ana Plan Bağlantısı (8 Aralık 2026):** İlk 10 seviye (`GameplayData_Level01..10.asset`) **Faz 1 — Adım 1** ile oluşturulmuştur. İlk 10 bölüm + 3 meydan okuma dengelemesi **Faz 3 — Adım 18**'de, Seviye 11–100'ün kademeli oyuna açılması ise **Faz 4 — Adım 20**'de yürütülür ([`YOL_HARITASI_VE_BUYUME_PLANI.md`](YOL_HARITASI_VE_BUYUME_PLANI.md)).

Bu belge, **Merge Shooter Cartoon** oyunu için 1. seviyeden 100. seviyeye kadar tasarlanan tüm oyun içi dinamikleri, zorluk eğrisini (difficulty curve), düşman dalga dağılımlarını, kule birleştirme (merge) gereksinimlerini, ekonomi/ödül dengesini ve boss savaşlarını içermektedir.

Tüm veriler makine tarafından okunabilir formatta [`LEVELS_100_MASTER_DATA.json`](file:///d:/-Merge-Shooter-Cartoon/LEVELS_100_MASTER_DATA.json) dosyasında saklanmaktadır. İstendiğinde tek tıkla oyuna aktarılabilir.

---

## 🎮 1. Temel Oyun Tasarımı ve İlerleme Felsefesi (Core Pillars)

1. **Merge & Power Scaling:**
   - Kuleler 1'den 10'a kadar seviyelere (Tier 1 Archer -> Tier 10 Plasma) sahiptir.
   - Her 10 seviyelik bölümde oyuncunun tahtasında en az bir üst tier kule oluşturmuş olması hedeflenir.
2. **Dalga Dinamiği (Pacing & Wave Intensity):**
   - **Giriş / Erken Seviyeler (1-10):** Düşmanlar yavaş tempolu (spawn delay: 2.5s - 1.0s), kule yerleştirme ve koridor savunmasını öğretir.
   - **Orta Seviyeler (11-40):** Zırhlı ve hızlı düşmanlar (Shadow Stalker, Stone Golem) koridorlara baskı kurar.
   - **İleri Seviyeler (41-70):** Yüksek saldırı gücü ve dayanıklılığa sahip Berserker ve Ogre akınları.
   - **Kabus / Son Seviyeler (71-100):** Sıkışık, hızlı (spawn delay: 0.7s - 0.4s) ve karmaşık koridor akınları.
3. **Mini-Boss ve Büyük Boss Aşamaları:**
   - **Her 5. Seviye (5, 15, 25, 35, 45, 55, 65, 75, 85, 95):** Mini-Boss eşiği. Dalganın arkasında 2 adet ağır dayanıklı yaratık gelir.
   - **Her 10. Seviye (10, 20, 30, 40, 50, 60, 70, 80, 90, 100):** Bölüm Sonu Boss'u. Dalganın en sonunda özel müzik/fanfar gecikmesi (2.5s) ile devasa can ve hasara sahip Boss yaratığı sahneye iner.

---

## 🏰 2. Dünyalar / Bölümler (10 Ana Bölüm)

| Bölüm # | Seviye Aralığı | Bölüm Adı | Hakim Düşman Türleri | Bölüm Sonu Boss'u |
|:---:|:---:|:---|:---|:---|
| **1** | 1 - 10 | **Green Outskirts** | Goblin Scout, Goblin Runner, Orc Warrior | **Dragon Overlord** |
| **2** | 11 - 20 | **Scorched Canyons** | Orc Guard, Troll Brute, Goblin Runner | **Molten Behemoth** |
| **3** | 21 - 30 | **Cursed Crypts** | Shadow Stalker, Orc Guard, Troll Brute | **Lich King Malakor** |
| **4** | 31 - 40 | **Shadow Woodlands** | Shadow Stalker, Stone Golem, Troll Brute | **Void Horror** |
| **5** | 41 - 50 | **Frozen Tundra** | Stone Golem, Berserker Chieftain, Stalker | **Frostbite Leviathan** |
| **6** | 51 - 60 | **Volcanic Abyss** | Berserker Chieftain, Ogre Tyrant, Golem | **Inferno Colossus** |
| **7** | 61 - 70 | **Cyber Ruins** | Ogre Tyrant, Stone Golem, Berserker | **Apex Cyber-Titan** |
| **8** | 71 - 80 | **Astral Citadel** | Dragon Overlord, Ogre Tyrant, Berserker | **Astral Overmind** |
| **9** | 81 - 90 | **Void Realm** | Ogre Tyrant, Dragon Overlord, Berserker | **Elder Devourer** |
| **10** | 91 - 100 | **Chaos Citadel** | Dragon Overlord, Ogre Tyrant, Berserker | **Chaos Sovereign - The Eternal** |

---

## 📊 3. 100 Seviyelik Detaylı Veri Tablosu

| Level | Gameplay ID | Tür | Kule Sayısı | Önerilen Tier | Düşman | Spawn Aralığı | Altın Ödülü |
|:---:|:---|:---:|:---:|:---:|:---:|:---:|:---:|
| **1** | `Level_01_Green_Outskirts` | Normal | 2 | Tier 1 | 4 | 2.50s | 58 G |
| **2** | `Level_02_First_Merge` | Normal | 3 | Tier 1-2 | 6 | 2.46s | 70 G |
| **3** | `Level_03_Orc_Scouts` | Normal | 4 | Tier 1-2 | 8 | 2.44s | 85 G |
| **4** | `Level_04_Shielded_Advance` | Normal | 5 | Tier 1-3 | 10 | 2.42s | 102 G |
| **5** | `Level_05_MINIBOSS_Green_Outskirts` | **Mini-Boss** | 6 | Tier 1-3 | 12 | 2.40s | 120 G |
| **6** | `Level_06_Green_Outskirts` | Normal | 6 | Tier 2-4 | 14 | 2.38s | 140 G |
| **7** | `Level_07_Green_Outskirts` | Normal | 7 | Tier 2-5 | 16 | 2.36s | 162 G |
| **8** | `Level_08_Green_Outskirts` | Normal | 8 | Tier 3-6 | 18 | 2.34s | 184 G |
| **9** | `Level_09_Green_Outskirts` | Normal | 8 | Tier 4-7 | 20 | 2.32s | 208 G |
| **10** | `Level_10_BOSS_Dragon_Overlord` | **BOSS** | 9 | Tier 5-9 | 22 | 2.30s | 233 G |
| **11** | `Level_11_Scorched_Canyons` | Normal | 5 | Tier 2-3 | 8 | 2.28s | 259 G |
| **12** | `Level_12_Scorched_Canyons` | Normal | 6 | Tier 2-4 | 9 | 2.26s | 286 G |
| **13** | `Level_13_Scorched_Canyons` | Normal | 6 | Tier 2-4 | 10 | 2.24s | 315 G |
| **14** | `Level_14_Scorched_Canyons` | Normal | 6 | Tier 3-4 | 11 | 2.22s | 344 G |
| **15** | `Level_15_MINIBOSS_Scorched_Canyons` | **Mini-Boss** | 7 | Tier 3-5 | 13 | 2.20s | 374 G |
| **16** | `Level_16_Scorched_Canyons` | Normal | 7 | Tier 3-5 | 13 | 2.18s | 406 G |
| **17** | `Level_17_Scorched_Canyons` | Normal | 7 | Tier 3-5 | 14 | 2.16s | 438 G |
| **18** | `Level_18_Scorched_Canyons` | Normal | 7 | Tier 4-6 | 14 | 2.14s | 471 G |
| **19** | `Level_19_Scorched_Canyons` | Normal | 7 | Tier 4-6 | 15 | 2.12s | 506 G |
| **20** | `Level_20_BOSS_Molten_Behemoth` | **BOSS** | 8 | Tier 4-7 | 19 | 2.10s | 541 G |
| **21-29** | `Level_21-29_Cursed_Crypts` | Karışık | 7-8 | Tier 3-6 | 14-18 | 2.08s - 1.92s | 577 - 892 G |
| **30** | `Level_30_BOSS_Lich_King_Malakor` | **BOSS** | 9 | Tier 4-8 | 21 | 1.90s | 940 G |
| **31-39** | `Level_31-39_Shadow_Woodlands` | Karışık | 8-9 | Tier 4-7 | 17-21 | 1.88s - 1.72s | 988 - 1410 G |
| **40** | `Level_40_BOSS_Void_Horror` | **BOSS** | 10 | Tier 5-8 | 25 | 1.70s | 1466 G |
| **41-49** | `Level_41-49_Frozen_Tundra` | Karışık | 9-10 | Tier 5-8 | 21-25 | 1.68s - 1.52s | 1523 - 2056 G |
| **50** | `Level_50_BOSS_Frostbite_Leviathan` | **BOSS** | 11 | Tier 6-9 | 28 | 1.50s | 2125 G |
| **51-59** | `Level_51-59_Volcanic_Abyss` | Karışık | 10-11 | Tier 6-9 | 25-29 | 1.48s - 1.32s | 2196 - 2842 G |
| **60** | `Level_60_BOSS_Inferno_Colossus` | **BOSS** | 12 | Tier 7-10 | 32 | 1.30s | 2928 G |
| **61-69** | `Level_61-69_Cyber_Ruins` | Karışık | 10-12 | Tier 7-10 | 29-33 | 1.28s - 1.12s | 3015 - 3778 G |
| **70** | `Level_70_BOSS_Apex_Cyber_Titan` | **BOSS** | 13 | Tier 7-10 | 36 | 1.10s | 3878 G |
| **71-79** | `Level_71-79_Astral_Citadel` | Karışık | 11-12 | Tier 8-10 | 33-37 | 1.08s - 0.92s | 3979 - 4862 G |
| **80** | `Level_80_BOSS_Astral_Overmind` | **BOSS** | 13 | Tier 8-10 | 40 | 0.90s | 4976 G |
| **81-89** | `Level_81-89_Void_Realm` | Karışık | 11-13 | Tier 8-10 | 36-41 | 0.88s - 0.72s | 5092 - 6100 G |
| **90** | `Level_90_BOSS_Elder_Devourer` | **BOSS** | 14 | Tier 9-10 | 44 | 0.70s | 6231 G |
| **91-99** | `Level_91-99_Chaos_Citadel` | Karışık | 12-13 | Tier 9-10 | 40-45 | 0.68s - 0.52s | 6363 - 7500 G |
| **100** | `Level_100_BOSS_Chaos_Sovereign` | **BÜYÜK FİNAL** | 14 | Tier 10 | 49 | 0.50s | 8000 G |

*(100 seviyenin tamamının satır satır ayrıntılı nesne listesi `LEVELS_100_MASTER_DATA.json` içerisindedir).*

---

## ⚡ 4. "Verileri Direkt Oyuna Geçir" Komutu Nasıl Çalışır?

Gereksiniminiz doğrultusunda verileri tek bir hamlede oyuna aktarabilmeniz için 2 farklı hızlı yöntem hazırlanmıştır:

### Yöntem 1: Unity Editör Menüsünden Tek Tıkla
1. Unity Editörünü açın.
2. Üst menü çubuğundan **`Tools -> Merge Shooter -> 100 Seviye Verilerini Oyuna Aktar`** seçeneğine tıklayın.
3. Editör tüm 100 seviyeyi oluşturur ve `Assets/Resources/ScriptableObjects/Levels/` klasörüne kaydeder.

### Yöntem 2: Konsoldan / Terminalden Tek Komutla
Terminalden şu komutu çalıştırmanız yeterlidir:
```powershell
powershell -ExecutionPolicy Bypass -File generate_all_100_levels.ps1
```
Bu komut Unity kapalı olsa dahi 1 saniyede 100 seviyenin tamamını (`GameplayData_Level01.asset` .. `GameplayData_Level100.asset`) eksiksiz olarak oluşturur.

---

## 🎯 5. Şu Anda Hazır Olan 10 Seviye
Oyunu hemen test edebilmeniz için ilk 10 seviye (`GameplayData_Level01.asset` .. `GameplayData_Level10.asset`) oluşturulmuş ve [`Assets/Resources/ScriptableObjects/Levels/`](file:///d:/-Merge-Shooter-Cartoon/Assets/Resources/ScriptableObjects/Levels/) klasörüne yerleştirilmiştir.

[`GameManager.cs`](file:///d:/-Merge-Shooter-Cartoon/Assets/Scripts/Game/GameManager.cs) içerisindeki `currentLevelNumber` alanına 1 ile 10 arasında bir değer vererek dilediğiniz seviyeyi anında deneyimleyebilirsiniz.

