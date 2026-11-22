# UI Tasarım Prensipleri ve Hizalama Standartları (UI Design Principles)

Bu belge, projedeki tüm UI (User Interface) tasarımlarında, prefab oluşturma süreçlerinde ve dinamik UI kodlarında zorunlu olarak uyulması gereken temel prensipleri ve kullanıcının belirlediği kesin anchor formüllerini içerir.

---

## 1. Alt Objelerin Normalize Anchor Odaklı Konumlandırılması (Normalized Anchor System)

Buton, panel veya kart gibi herhangi bir UI elemanının içerisine yerleştirilen alt objeler (`Icon`, `Badge`, `Base`, `Text (TMP)`, `Image` vb.) **sabit piksel boyutları (`sizeDelta`) yerine parent objeye göre normalize edilmiş anchor alanları** ile konumlandırılır.

- **Sıfır Offset Kuralı:**
  ```csharp
  rectTransform.pivot = new Vector2(0.5f, 0.5f);
  rectTransform.anchoredPosition = Vector2.zero;
  rectTransform.sizeDelta = Vector2.zero;
  rectTransform.offsetMin = Vector2.zero;
  rectTransform.offsetMax = Vector2.zero;
  ```
- Bu yaklaşım sayesinde ekran çözünürlüğü veya buton boyutu nasıl ölçeklenirse ölsün, alt objeler parent sınırlarının dışına asla taşmaz ve piksel kayması yaşanmaz.

---

## 2. Dikey Hizalama ve 3D Gölge Güvenli Alanı (Vertical Pockets - Y Ekseni)

- Karikatürize 3D butonlarda alt %33'lük kısım butonun 3D gölgesi ve bevel derinliğidir (`btn01`, `btn02`).
- Bu nedenle içerik butonun dikey merkezine değil, basılabilir düz üst yüzeyine yerleştirilmelidir:
  - **Alt Sınır (`anchorMin.y`):** `0.33` (Metinler için `0.35`)
  - **Üst Sınır (`anchorMax.y`):** `0.77` - `0.83`
- Bu kural tüm butonlarda görselin butonun 3D tabanına ve kenarlıklarına taşmasını kesin olarak önler.

---

## 3. Yatay Hizalama Standartları (Horizontal Layout - X Ekseni)

### A. Tekil İkonlu Butonlar (`ShopBtn`, `TrashBtn`)
- **Simetrik Ortalama:** Sol ve sağ kenarlardan eşit %25 marjin bırakılır:
  - `anchorMin = (0.25, 0.33)`
  - `anchorMax = (0.75, 0.77 - 0.80)`
  - `offsetMin = (0, 0)`, `offsetMax = (0, 0)`

### B. İkili Elemanlı Butonlar (`BuyBtn`, `UpgradeBtn` - İkon + Fiyat/Metin)
Buton yüzeyi iki işlevsel alana bölünür:
1. **İkon Alanı (Sol Cep):**
   - `anchorMin = (0.13, 0.33)`
   - `anchorMax = (0.40, 0.83)`
   - `offsetMin = (0, 0)`, `offsetMax = (0, 0)`
2. **Metin Alanı (Sağ Cep):**
   - `anchorMin = (0.42, 0.35)`
   - `anchorMax = (0.85, 0.80)`
   - `offsetMin = (0, 0)`, `offsetMax = (0, 0)`
   - `%0.40` ile `%0.42` arasında çakışmayı önleyen doğal bir ayırıcı boşluk bulunur.
3. **Alt Rozet / Kalkan Rozeti (`BuyBtn -> Icon -> Badge`):**
   - İkonun kendi koordinat sisteminde sağ-alt köşesine sabitlenir:
   - `anchorMin = (0.60, 0.20)`
   - `anchorMax = (0.90, 0.70)`
   - `offsetMin = (0, 0)`, `offsetMax = (0, 0)`

---

## 4. Referans Tablo (Uygulanan Değerler)

| Buton | Alt Obje | Anchor Min (X, Y) | Anchor Max (X, Y) | Offset Min / Max | Size Delta | Pivot |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **ShopBtn** | Icon | `(0.25, 0.33)` | `(0.75, 0.77)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |
| **BuyBtn** | Icon | `(0.13, 0.33)` | `(0.40, 0.83)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |
| | ↳ Badge | `(0.60, 0.20)` | `(0.90, 0.70)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |
| | Text (TMP) | `(0.42, 0.35)` | `(0.85, 0.80)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |
| **UpgradeBtn** | Icon | `(0.13, 0.33)` | `(0.40, 0.83)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |
| | Text (TMP) | `(0.42, 0.35)` | `(0.85, 0.80)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |
| **TrashBtn** | Icon | `(0.25, 0.33)` | `(0.75, 0.80)` | `(0, 0)` / `(0, 0)` | `(0, 0)` | `(0.5, 0.5)` |

---

## 5. Güvenlik ve Render Kuralları

1. **`preserveAspect = true`:** Tüm `Image` bileşenlerinde aktif olmalıdır; ikonlar asla basık veya çekik görünmemelidir.
2. **`RectMask2D`:** Her butonun kök objesinde bulunmalıdır; olası taşmalar render katmanında maskelenir.
3. **`enableAutoSizing = true`:** Tüm `TextMeshProUGUI` bileşenlerinde aktif olmalı, `fontSizeMin = 20`, `fontSizeMax = 44`, `textWrappingMode = NoWrap` ve `overflowMode = Ellipsis` olmalıdır.
