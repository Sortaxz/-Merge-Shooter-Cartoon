# ⚖️ Merge Shooter Cartoon - Oyun İçi Denge Sistemi (Balance System)

Bu dokümantasyon, **Merge Shooter Cartoon** projesindeki kule (Tower) ve düşman (Enemy) birimlerinin seviye bazlı istatistiklerini, matematiksel denge formüllerini ve oyun ekonomisi prensiplerini eksiksiz ve anlaşılır bir şekilde açıklar.

---

## 🎯 1. Denge Felsefesi (Core Philosophy)

### 🔹 Merge (Birleştirme) Kuralı: `2 x Tier N < 1 x Tier (N+1)`
Merge oyunlarında oyuncunun iki kuleyi birleştirip tek bir kuleye dönüştürmesi her zaman **karlı ve tatmin edici** hissettirmelidir:
* İki adet aynı seviye kule birleştirildiğinde (`Tier N + Tier N = Tier N+1`), yeni kulenin DPS (Saniye Başına Hasar) değeri önceki iki kulenin toplamından yaklaşık **%5 - %15 daha fazladır**.
* Birleştirme işlemi ayrıca grid üzerinde **1 boş slot** açarak yeni kule spawn etme imkânı sağlar.
* Seviye arttıkça yalnızca hasar artmaz; menzil, atış sıklığı, şarjör kapasitesi ve mermi hızı artarken, ıskalama şansı (`missChance`) ve yeniden doldurma süresi (`reloadDuration`) belirgin şekilde iyileşir.

### 🔹 Düşman Çeşitliliği ve Tehdit Rolleri
Düşmanlar yalnızca düz bir can artışına sahip değildir; farklı taktiksel rollere ayrılmıştır:
1. **Hafif & Hızlı Koşucular (Runner / Assassin):** Düşük zırh, yüksek hareket hızı ve kaçınma (`blockChance`) ile kule hatlarını yarmaya çalışır (*Goblin Runner, Shadow Stalker*).
2. **Ağır Zırhlı Tanklar (Tank / Golem):** Yüksek zırh (`armor`) ve devasa can havuzuyla arkadaki birimleri korur (*Orc Guard, Stone Golem, Ogre Tyrant*).
3. **Dengeli Savaşçılar (Fighter):** Standart hız ve ortalama dayanıklılık/hasar dengesi (*Orc Warrior, Troll Brute, Berserker*).
4. **Final Boss (Overlord):** Yüksek menzil, ezici vuruş gücü, yüksek zırh ve blok şansı barındıran bölüm sonu canavarı (*Dragon Overlord*).

---

## 🏹 2. Kule Seviye ve Denge Tablosu (Tower Stats)

Tüm kuleler `Assets/Resources/ScriptableObjects/Towers/` altında ScriptableObject (`TowerDataSO`) olarak yapılandırılmıştır.

| Tier | Kule Adı | Can (HP) | Zırh (Armor) | Tek Vuruş Hasarı | Menzil (Range) | Atış Hızı (FireRate) | Iskalama (Miss %) | Şarjör (Mag) | Reload (sn) | Mermi Hızı | Efektif DPS* |
|:---:|:---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| **1** | Tower Lv.1 (Archer) | 100 | 0 | 12 | 3.0 m | 1.00 /s | %15 | 8 | 2.2 s | 10 | **~8.0** |
| **2** | Tower Lv.2 (Crossbow) | 140 | 2 | 22 | 3.2 m | 1.15 /s | %12 | 10 | 2.0 s | 12 | **~18.1** |
| **3** | Tower Lv.3 (Ballista) | 200 | 5 | 38 | 3.5 m | 1.30 /s | %10 | 12 | 1.9 s | 14 | **~36.9** |
| **4** | Tower Lv.4 (Cannon) | 280 | 8 | 65 | 3.8 m | 1.50 /s | %8 | 15 | 1.8 s | 16 | **~76.0** |
| **5** | Tower Lv.5 (Mortar) | 390 | 12 | 110 | 4.2 m | 1.75 /s | %6 | 18 | 1.6 s | 18 | **~156.6** |
| **6** | Tower Lv.6 (Arcane) | 540 | 18 | 185 | 4.6 m | 2.00 /s | %4 | 22 | 1.5 s | 22 | **~312.6** |
| **7** | Tower Lv.7 (Sniper) | 740 | 25 | 310 | 5.0 m | 2.30 /s | %3 | 26 | 1.3 s | 26 | **~620.3** |
| **8** | Tower Lv.8 (Tesla) | 1000 | 35 | 510 | 5.5 m | 2.60 /s | %2 | 30 | 1.2 s | 30 | **~1,177.0** |
| **9** | Tower Lv.9 (Inferno) | 1350 | 48 | 840 | 6.0 m | 3.00 /s | %1 | 35 | 1.0 s | 35 | **~2,296.8** |
| **10**| Tower Lv.10 (Plasma) | 1800 | 65 | 1380 | 6.8 m | 3.50 /s | %0 | 40 | 0.8 s | 42 | **~4,513.5** |

> *\* **Efektif DPS Formülü:** Şarjör atış süresi, yeniden doldurma süresi ve ıskalama payı hesaba katılarak hesaplanmıştır:  
> `Döngü Süresi = (Şarjör / Atış Hızı) + Reload Süresi`  
> `Efektif DPS = ((Şarjör * Hasar) / Döngü Süresi) * (1 - (MissChance / 100))`*

---

## 👾 3. Düşman Seviye ve Denge Tablosu (Enemy Stats)

Tüm düşmanlar `Assets/Resources/ScriptableObjects/Enemies/` altında ScriptableObject (`EnemyDataSO`) olarak yapılandırılmıştır.

| Tier | Düşman Adı | Rol / Tip | Can (HP) | Zırh | Blok % | Hız (m/s) | Hasar | Menzil | Atış Hızı | Şarjör | Reload | Altın Ödülü | Skor |
|:---:|:---|:---|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|:---:|
| **1** | Goblin Scout | Keşifçi | 60 | 0 | %0 | 2.2 | 5 | 1.5 m | 0.8 /s | 3 | 2.5 s | 10 💰 | 50 ⭐️ |
| **2** | Goblin Runner | Hızlı Koşucu | 95 | 1 | %3 | 2.6 | 8 | 1.5 m | 1.0 /s | 4 | 2.2 s | 15 💰 | 80 ⭐️ |
| **3** | Orc Warrior | Standart Savaşçı | 150 | 3 | %5 | 1.8 | 14 | 2.0 m | 0.9 /s | 4 | 2.2 s | 25 💰 | 130 ⭐️ |
| **4** | Orc Guard | Kalkanlı Muhafız | 230 | 6 | %10 | 1.6 | 20 | 2.0 m | 0.8 /s | 5 | 2.4 s | 40 💰 | 200 ⭐️ |
| **5** | Troll Brute | Mini-Boss / Ezici | 360 | 10 | %5 | 1.4 | 32 | 2.5 m | 0.7 /s | 5 | 2.5 s | 65 💰 | 320 ⭐️ |
| **6** | Shadow Stalker | Çevik Suikastçı | 310 | 5 | %20 | 3.0 | 48 | 2.8 m | 1.4 /s | 6 | 1.8 s | 95 💰 | 480 ⭐️ |
| **7** | Stone Golem | Taş Tank | 600 | 22 | %8 | 1.2 | 65 | 2.0 m | 0.6 /s | 4 | 3.0 s | 140 💰 | 700 ⭐️ |
| **8** | Berserker Chieftain | Vahşi Lider | 900 | 18 | %12 | 2.1 | 95 | 3.0 m | 1.2 /s | 8 | 2.0 s | 210 💰 | 1050 ⭐️ |
| **9** | Ogre Tyrant | Yarı-Boss Dev | 1450 | 28 | %10 | 1.3 | 145 | 3.5 m | 0.9 /s | 8 | 2.5 s | 320 💰 | 1600 ⭐️ |
| **10**| Dragon Overlord | Epik Final Boss | 2400 | 40 | %15 | 1.0 | 220 | 4.5 m | 1.1 /s | 10 | 2.2 s | 500 💰 | 3000 ⭐️ |

---

## 📐 4. Savaş Mekaniği ve Matematiksel Formüller (Combat Math)

Oyun içi hesaplamalarda kullanılan temel kurallar ve formüller aşağıdadır:

### 1. Hasar ve Zırh Azaltma (Damage & Armor Mitigation)
```csharp
// Gelen mermi hasarı hedefin zırh değerine göre kırılır.
// Minimum hasar tabanı 1 olarak korunur (hasarsızlık bug'ını önler).
float netDamage = Mathf.Max(1f, rawDamage - targetArmor);
```

### 2. Iskalama ve Bloklama (Accuracy & Evasion)
```csharp
// Kule atışının isabet edip etmediği kontrol edilir:
bool isHit = UnityEngine.Random.Range(0f, 100f) >= attackerMissChance;

// İsabet etse dahi düşmanın savuşturma (bloklama) şansı kontrol edilir:
bool isBlocked = UnityEngine.Random.Range(0f, 100f) < defenderBlockChance;

if (!isHit || isBlocked)
{
    // Hasar uygulanmaz, ekranda "Miss" veya "Blocked" efekti çıkar.
}
```

### 3. TTK (Time-To-Kill) Örnek Denge Simülasyonu
* **Tier 1 Archer vs. Tier 1 Goblin Scout:**
  * Goblin Canı: 60, Zırh: 0.
  * Archer Vuruş: 12 hasar -> 5 vuruşta öldürür.
  * Archer Atış Hızı: 1 vuruş/sn (%85 isabet).
  * Ortalama Öldürme Süresi: **~5.8 saniye** (Goblin 2.2 m/s ile 12.7 metre yol kateder).
* **Tier 4 Cannon vs. Tier 4 Orc Guard:**
  * Orc Guard Canı: 230, Zırh: 6.
  * Cannon Vuruş: 65 - 6 = 59 Net Hasar -> 4 vuruşta öldürür.
  * Cannon Atış Hızı: 1.5 atış/sn (%92 isabet).
  * Ortalama Öldürme Süresi: **~2.9 saniye**.
* **Tier 10 Plasma Tower vs. Tier 10 Dragon Overlord:**
  * Dragon Canı: 2400, Zırh: 40.
  * Plasma Vuruş: 1380 - 40 = 1340 Net Hasar -> 2 vuruşta devirir.
  * Ortalama Öldürme Süresi: **~0.6 saniye** (Maksimum seviye tatmini).

---

## 💰 5. Ekonomi ve Ödül Eğrisi (Economy Progression)

* **Altın Kazanımı:** 1. seviyede 10 altından başlayarak 10. seviyede 500 altına kadar aşamalı olarak katlanır. Bu artış, yeni kule satın alma ve birleştirme maliyetlerindeki üssel artışı karşılayacak biçimde ölçeklenmiştir.
* **Skor Katkısı:** Düşman seviyesine göre 50 puandan 3000 puana kadar yükselir; yüksek seviyeli dalgaları temizlemek liderlik tablosunda katlanarak ödüllendirilir.

---

## 📁 6. İlgili Dosyalar ve Kaynaklar

* **Kule Verileri:** [`Assets/Resources/ScriptableObjects/Towers/`](Assets/Resources/ScriptableObjects/Towers/)
  * `TowerData_01.asset` ... `TowerData_10.asset` ve varsayılan `TowerDataSO.asset`
* **Düşman Verileri:** [`Assets/Resources/ScriptableObjects/Enemies/`](Assets/Resources/ScriptableObjects/Enemies/)
  * `EnemyData_01.asset` ... `EnemyData_10.asset` ve varsayılan `EnemyDataSO.asset`
* **Bölüm / Oynanış Yapılandırması:** [`GameplayData.asset`](Assets/Resources/ScriptableObjects/GameplayData.asset)
* **Veri Modelleri:** [`TowerData.cs`](Assets/Scripts/Game/Data/TowerData.cs) & [`EnemyData.cs`](Assets/Scripts/Game/Data/EnemyData.cs)
* **Geliştirme Günlüğü:** [`GELISTIRMELER.md`](GELISTIRMELER.md)

