# Tutorial Görsel Sunum Sistemi (Adım 10A)

Bu klasör, mevcut `MicroTutorialController` görev/ilerleme otoritesinin üzerine eklenen **görsel işaretçi sunum katmanını** içerir.

## Bileşenler

- **`TutorialPointerPresenter.cs` (`UI.Tutorial`)**:
  - `CraftPix Type 2` PNG parçalarını (`Hand1.png`, `Hand2.png`, `Arrow.png`, `Circle.png`) uGUI üzerinde oynatır.
  - Görev sırası, kayıt (`PlayerData.TutorialCompleted` / `TutorialStep`) veya savaş engeli (`IsTutorialBlockingCombat`) yönetmez; yalnızca `MicroTutorialController.ActivateStep(...)` tarafından iletilen `step`, `source`, `target` bilgilerini sunar.
- **Prefab:** [`Assets/Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab`](../../../Prefabs/UI/Tutorial/MicroTutorialOverlay.prefab)
  - `PromptBanner` + `PromptText` + `SkipTutorialBtn`
  - `PointerLayer` (`CanvasGroup`: `blocksRaycasts = false`, `interactable = false`)
    - `CircleRing` (`Circle.png`, `preserveAspect = true`, `raycastTarget = false`)
    - `DirectionArrow` (`Arrow.png`, `preserveAspect = true`, `raycastTarget = false`)
    - `HandTipPivot` (ortak parmak ucu referansı)
      - `HandNormal` (`Hand1.png`, parmak ucu pivotu `(0.242, 0.958)`)
      - `HandPressed` (`Hand2.png`, parmak ucu pivotu `(0.407, 0.905)`)

## Sözleşme ve Yaşam Döngüsü

1. **Tek Yazar Kuralı:** `TutorialPointerPresenter.HasValidVisuals == true` iken `MicroTutorialController.Update()` el pozisyonuna yazmaz; animasyonu yalnızca presenter yönetir. Sprite/prefab eksikse mevcut basit fallback işaretçiye dönülür.
2. **Tıklama Geçirgenliği:** Tüm el, ok ve halka görsellerinde `raycastTarget = false`, `PointerLayer` üzerinde `blocksRaycasts = false` ayarlıdır. `SkipTutorialBtn` her zaman tıklanabilir kalır.
3. **Sürükleme & Pause:** `TowerMovementController.OnDragPreviewUpdated` ile yalnız işaretçi gizlenir (`SetDragHidden(true)`), `guideRoot` ve `IsTutorialBlockingCombat` aktif kalır. `PauseMenuController.OnPauseOpened` ile işaretçi askıya alınır (`SetPaused(true)`).
4. **Sahne Kurulumu:** `Tools -> Setup Micro-Tutorial & Merge Preview In Trail Scene` komutu sprite import ayarlarını doğrular, `MicroTutorialOverlay.prefab` dosyasını oluşturur/günceller ve `Trail.unity` içindeki `MicroTutorialSystem` nesnesine idempotent olarak bağlar.
