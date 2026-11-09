# 📋 Merge Shooter Cartoon - Değişiklik ve Test Rehberi (Changelog & Test Guide)

Bu dokümanda son geliştirme oturumunda yapılan tüm kritik değişiklikler, çözülen hatalar ve bu özellikleri oyun içinde adım adım nasıl test edebileceğiniz yer almaktadır.

---

## 🛠️ 1. Yapılan Değişiklikler Özeti

### A. Çift Işın (Dual Beam) & Mermi Dokusu Düzeltmesi
- **Görsel Temizliği (`Assets/Picture/Bullets/` & `Assets/Resources/Picture/Bullets/`):**
  - Orijinal `1.png`, `2.png`, `3.png`, `4.png` dosyaları içerisinde yan yana iki farklı mermi (biri damla, biri ince şerit) barındırıyordu. Bu durum ışının sağ tarafında ince çizgi/yarık (slit) oluşmasına sebep oluyordu.
  - Tüm mermi dokuları merkezlenmiş, pürüzsüz kenarlı (anti-aliased), saf beyaz ve HDR neon ışımaya tam uyumlu damla mermi dokusuyla yenilendi.
- **`TowerBeamEffect.cs`:**
  - `SynchronizeSecondLineRenderer()` ve `UpdateBeamPositions()` içerisindeki `widthMultiplier` değerleri her iki ışın için de `1f` olarak eşitlendi.
  - İkinci ışının (`SecondBeam`) genişliği, materyali, tiling ve kayma hızı birinci ışınla birebir senkronize edildi.
  - `OnValidate()` içerisindeki `SendMessage` ve prefab yükleme hataları `delayCall` ve güvenli tarama ile tamamen çözüldü.

### B. Mermi (Projectile) & Vuruş Tepkileri (Knockback, Stun, Slow)
- **Yeni Mermi Sistemi (`Projectile.cs`):**
  - Kuleler ateş ettiğinde namludan çıkan, hedefe doğru ilerleyen görsel mermi prefab'i (`Bullet_Prefab.prefab`) oluşturuldu.
  - Merminin çarpma anında düşmana possesses ettiği statlara göre tepki vermesi sağlandı:
    - **Hasar (Damage):** Düşman canını azaltır.
    - **Geri İtme (Knockback):** Düşmanı belirli bir mesafe geriye iter.
    - **Sersemletme (Stun):** Düşmanın hareketini ve saldırısını süre boyunca kilitler.
    - **Yavaşlatma (Slow):** Düşmanın hızını belirli oranda düşürür.
    - **Alan Hasarı (Area Damage) & Delme (Pierce):** Tanımlıysa etraftaki diğer düşmanları da etkiler.
- **`TowerCombatController.cs` & `TowerData.cs`:**
  - Kule ateş anında `Bullet_Prefab` spawn edilir; çift ışınlı kulelerde her iki namludan mermi fırlatılır.
  - ScriptableObject kule verilerine knockback, stun, slow vb. özellikler bağlandı.

### C. Düşman Can Barları (Enemy Healthbar)
- **Görsel Eksikliklerin Giderilmesi:**
  - `Assets/Resources/Picture/User interfaces/enemy hp bar/` klasörüne `enemy hp bar bg.png` ve `enemy hp bar fg.png` eklendi.
  - Can barı üzerinde dinamik olarak kalan canı ve maksimum canı gösteren Text bileşeni entegre edildi.
- **Can Değerleri ve Prefab Güncellemeleri:**
  - Tüm canavar prefab'larında (`Monster01` - `Monster10`) `currentHealth` değerinin 0 kalması sorunu düzeltildi; tier seviyelerine uygun gerçekçi can değerleri atandı.
  - Hasar alındığında yeşil dolgu barının azalarak can miktarını anlık yansıtması sağlandı.

### D. Aktif Slot ve Düşman Yolu Boyut Kilidi
- **`GameManager.cs` & `TowerMovementController.cs`:**
  - Kule aktif slota yerleştirildiğinde veya kule yok olduğunda aktif slotun büyümesini önlemek için `ignoreLayout = true` ve pozisyon sabitleme mantığı uygulandı.
  - Aktif slot yok edildiğinde veya kule yok olduğunda, o slota ait düşman yolu (`enemyRoads[laneIndex]`) otomatik olarak gizlenir/disable edilir.

### E. Oyun Başlangıcında Ekranın / Koridorların Sağa Kayması Düzeltildi
- **Sorun:** Oyun başladığında sol tarafın boş kalması, tüm düşman yolları ve aktif slotların sağa doğru 540 piksel kayarak ekranın dışına taşması.
- **Kök Neden:** `LockLanesLayout()` metodunun slot ve koridorların anchor değerlerini `(0, 1)` (sol-üst) konumundan `(0.5, 0.5)` (merkez) konumuna dönüştürmesi nedeniyle sol yarı boş kalıyordu.
- **Düzeltme:**
  - `GameManager.LockLanesLayout()` metodu güncellendi: Anchor değerlerine dokunulmadan, hesaplanan tam dikey ve yatay `sizeDelta` ve `anchoredPosition` doğrudan kilitlendi.
  - Sahnede `EnemyRoads` ve `ActiveTowersBG` altındaki tüm 6 koridor ve 6 slotun orijinal `(0, 1)` anchor hizalaması restore edilip sahne kaydedildi.
  - 6 koridor artık ekranı soldan sağa tam kapsayacak şekilde kusursuz oturmaktadır.

---

## 🧪 2. Adım Adım Test Rehberi

Aşağıdaki adımları takip ederek yapılan değişiklikleri Unity Editör üzerinde hızlıca doğrulayabilirsiniz:

### Test 1: Ekran Hizalama & Koridorların Tam Yerleşimi Testi (Yeni Düzeltme)
1. Unity Editör'de **Play (Oynat)** butonuna basın.
2. Oyun başladığında ekranın sol yarısının boş kalıp kalmadığını kontrol edin.
3. **Beklenen Sonuç:**
   - 6 düşman koridoru (`EnemyRoads_0` ... `EnemyRoads_5`) ekranı soldan sağa eşit ve simetrik olarak kaplamalıdır.
   - Sol tarafta hiçbir boşluk/kayma olmamalı, tüm koridorlar ve altlarındaki aktif kule slotları tam hizalı durmalıdır.

### Test 1: Çift Işın (Dual Beam) Görsel Testi
1. Unity Editör'de **Play (Oynat)** butonuna basın veya Sahne görünümünde bir Kule seçin (örn. `Tower3_Prefab` veya `Tower4_Prefab`).
2. Kule objesinin altındaki `BeamEffect` objesini seçin.
3. Inspector'da `TowerBeamEffect` bileşenine gelin:
   - `Is Dual Beam` kutucuğunu işaretleyin (`true`).
4. **Beklenen Sonuç:**
   - İki ışın hattı namlunun sağına ve soluna eşit mesafede konumlanmalıdır.
   - Her iki hatta da yeşil damla mermiler **tamamen aynı boyutta, aynı genişlikte ve aynı formda** görünmelidir. Sağ tarafta daha önce görünen ince çizgi/yarık kesinlikle oluşmamalıdır.

---

### Test 2: Mermi Görünürlüğü ve Düşman Vuruş Tepkileri
1. Oyunu başlatın ve aktif slota bir kule yerleştirin.
2. Karşı yoldan bir düşman geldiğinde kulenin ateş etmesini bekleyin.
3. **Beklenen Sonuç:**
   - Kule ateş ettiğinde namludan yukarıya doğru uçan mermiler gözle görünür olmalıdır.
   - Mermi düşmana çarptığında:
     - Düşmanın hafifçe geriye itildiğini (Knockback),
     - Kule özelliğine göre düşmanın duraksadığını (Stun/Slow) gözlemleyin.

---

### Test 3: Düşman Can Barı Testi
1. Düşman kule menziline girdiğinde ve hasar aldığında düşmanın başının üzerindeki can barına bakın.
2. **Beklenen Sonuç:**
   - Can barı başlangıçta dolu (yeşil) görünmeli ve 0 olarak kalmamalıdır.
   - Mermiler çarptıkça yeşil bar pürüzsüz şekilde azalmalı ve can değeri güncellenmelidir.
   - Canı 0'a ulaşan düşman yok olmalı ve ölüm efekti oynamalıdır.

---

### Test 4: Aktif Slot ve Düşman Yolu Devre Dışı Kalma Testi
1. Kuleyi envanterden/grid'den alıp üstteki aktif savaş slotlarından birine yerleştirin.
2. Slotun boyutunun kule eklendiğinde genişlemediğini/sabit kaldığını doğrulayın.
3. Aktif kule yok olduğunda ilgili aktif slotun önündeki düşman yolunun (`EnemyRoad`) devre dışı bırakılarak gizlendiğini ve slotun genişlemediğini teyit edin.
