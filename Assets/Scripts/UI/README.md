# Modüler UI Yönetim Sistemi

Bu sistem, oyun içindeki kullanıcı arayüzlerini (UI) modüler, güvenli ve performanslı bir şekilde yönetmek için tasarlanmıştır. String (metin) eşleşmeleri yerine **Enum (`ScreenType`)** kullanılarak tip güvenliği (Type-Safety) sağlanır ve böylelikle isimleri yanlış yazma veya hatalı referanslardan kaynaklanan (`NullReferenceException`) hataların önüne geçilir.

## 🛠 Adım Adım Kurulum ve Kullanım

### Adım 1: Ekran Türlerini (ScreenType) Belirleme
Projenizde hangi ekranlara ihtiyacınız olduğunu `ScreenType.cs` dosyasına ekleyerek tanımlayın.
1. `Assets/Scripts/UI/ScreenType.cs` dosyasını açın.
2. İhtiyacınız olan ekranları virgüle dikkat ederek Enum'un içerisine ekleyin:
```csharp
public enum ScreenType
{
    None = 0,
    MainMenu = 1,
    Settings = 2,
    GameUI = 3,
    PauseMenu = 4,
    GameOver = 5,
    Shop = 6,
    Inventory = 7
    // Yeni ekranları buraya ekleyebilirsiniz.
}
```

### Adım 2: UI Panellerini Hazırlama (UIScreen)
Sahnenizdeki her bir UI Paneline (`MainMenuPanel`, `SettingsPanel` vb.) `UIScreen` scriptini bağlayın.
1. Hiyerarşide (Hierarchy) ilgili UI Panelini seçin.
2. Inspector üzerinden `Add Component` diyerek **`UIScreen`** scriptini ekleyin.
3. Script üzerindeki **`Screen Type`** açılır menüsünden (dropdown) bu panelin hangi ekranı temsil ettiğini seçin (Örn: `MainMenu`).
4. *ÖNEMLİ:* `On Screen Opened` ve `On Screen Closed` event'lerini kullanarak butonların tıklama özelliklerini ve diğer ilk atamaları (initialization) burada gerçekleştirin. Bu sayede ekran aktif olmadan hiçbir UI elementi bellekte çağrılmaz ve `NullReferenceException` hatalarından kurtulursunuz.

### Adım 3: UIManager'ı Sahneye Ekleme
Tüm ekranları tek bir merkezden yönetecek objeyi hazırlayın.
1. Sahnede sağ tıklayıp `Create Empty` diyerek boş bir GameObject oluşturun ve adını **"UIManager"** yapın.
2. Bu objeye `Add Component` diyerek **`UIManager`** scriptini ekleyin.
3. Sahnenizde (Hierarchy'de) yer alan, `UIScreen` scripti eklediğiniz **tüm panelleri** `UIManager` içerisindeki **`Screens`** listesine sürükleyip bırakın.

---

## 💻 Örnek Kullanımlar (Kod Üzerinden)

Kurulumu bitirdikten sonra, projenizdeki herhangi bir C# scriptinin içinden `UIManager`'ı çağırarak ekranlarınızı kolayca kontrol edebilirsiniz. `UIManager.Instance` kullanarak doğrudan erişim sağlayabilirsiniz.

### 1. Tek Bir Ekranı Açmak (Diğerleri Otomatik Kapanır)
Örneğin oyuncu oyuna girdiğinde sadece Ana Menüyü göstermek istiyorsunuz:
```csharp
using UI; // Dosyanızın en üstüne eklemeyi unutmayın
using UnityEngine;

public class GameFlowController : MonoBehaviour
{
    private void Start()
    {
        // Yalnızca Ana Menüyü açar, sahnede önceden açık olan diğer UIScreen'leri kapatır.
        UIManager.Instance.OpenScreen(ScreenType.MainMenu);
    }
}
```

### 2. Birden Fazla Ekranı Aynı Anda Açmak
Oyun oynanırken hem genel arayüzün (GameUI) hem de envanterin (Inventory) ekranda kalmasını isteyebilirsiniz:
```csharp
using UI; 
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public void OpenInventoryAndGameUI()
    {
        // Belirttiğiniz 2 ekranı açar, diğer tüm ekranları gizler.
        UIManager.Instance.OpenScreens(ScreenType.GameUI, ScreenType.Inventory);
    }
}
```

### 3. Sadece Belirli Bir Ekranı Kapatmak
Diğer açık olan ekranlara dokunmadan, açık olan bir popup'ı vs. kapatmak için:
```csharp
// Sadece Settings ekranını kapatır.
UIManager.Instance.CloseScreen(ScreenType.Settings);
```

### 4. Tüm Ekranları Kapatmak
Örneğin bir yükleme ekranına (Loading Screen) geçerken arkadaki hiçbir UI panelinin görünmesini istemiyorsanız:
```csharp
// Listede bulunan tüm UIScreen'leri gizler.
UIManager.Instance.CloseAllScreens();
```

---

## 🎯 Adım 10 & 10A: Merge Önizleme ve Mikro-Öğretici Bileşenleri

* **[`MergePreviewController.cs`](MergePreviewController.cs):** `TowerMovementController.OnDragPreviewUpdated` / `OnDragPreviewCleared` olaylarını dinler. Sürükleme sırasında hedef slottaki birleşme sonucunu (`T{N}+T{N} → T{N+1}` ve hasar), Tier 10 sınırını (`MAX TIER`) ve aktif koridordan çekilen kulelerde `HAT X BOŞALIR!` uyarısını raycast engellemeden (`blocksRaycasts = false`) gösterir.
* **[`MicroTutorialController.cs`](MicroTutorialController.cs):** Seviye 1 ve 2'de savaş akışını durdurmadan `DragToActiveSlot`, `BuyFirstTower` ve `MergeMatchingTowers` adımlarını yönetir. `Atla (Skip)` düğmesi kalıcıdır (`PlayerData.TutorialCompleted` + `PlayerPrefs`).
* **[`TutorialPointerPresenter.cs`](Tutorial/TutorialPointerPresenter.cs) & [`MicroTutorialOverlay.prefab`](../../Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab) (Adım 10A):** CraftPix Type 2 el (`Hand1`/`Hand2`), yön oku (`Arrow`) ve hedef halkası (`Circle`) görsellerini ortak parmak ucu pivotuyla sunar; sürükleme/pause anlarında yalnız işaretçiyi gizler, tıklamaları engellemez ve eksik asset durumunda basit fallback'e döner. Sahnede `Tools -> Setup Micro-Tutorial & Merge Preview In Trail Scene` ile `Trail.unity` içine yerleştirilir. (Ayrıntı: [`Tutorial/README.md`](Tutorial/README.md))
