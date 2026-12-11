using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game;
using SaveSystem;
using UI.Tutorial;

namespace UI
{
    public enum MicroTutorialStep
    {
        None = 0,
        DragToActiveSlot = 1,
        BuyFirstTower = 2,
        MergeMatchingTowers = 3,
        Completed = 4
    }

    /// <summary>
    /// Adım 10: Seviye 1 & 2 için uzun metin modalları olmadan, savaş alanını engellemeyen
    /// el/ok animasyonlu ve atlanabilir (Skip) etkileşimli mikro-öğretici kontrolcüsü.
    /// </summary>
    [DisallowMultipleComponent]
    public class MicroTutorialController : MonoBehaviour
    {
        public const string TutorialCompletedPrefKey = "MicroTutorial_Completed";
        public const string TutorialStepPrefKey = "MicroTutorial_Step";

        public static MicroTutorialController Instance { get; set; }

        [Header("UI Referansları")]
        [SerializeField] private GameObject overlayPrefab;
        [SerializeField] private GameObject guideRoot;
        [SerializeField] private RectTransform handPointerRect;
        [SerializeField] private TextMeshProUGUI promptText;
        [SerializeField] private Button skipButton;
        [SerializeField] private TutorialPointerPresenter pointerPresenter;

        [Header("Animasyon Ayarları")]
        [SerializeField] private float handSlideDuration = 1.15f;

        public MicroTutorialStep CurrentStep { get; private set; } = MicroTutorialStep.None;
        public bool IsTutorialActive => guideRoot != null && guideRoot.activeSelf && CurrentStep != MicroTutorialStep.None && CurrentStep != MicroTutorialStep.Completed;
        public string CurrentPromptText => promptText != null ? promptText.text : string.Empty;

        public static event Action<MicroTutorialStep> OnTutorialStepChanged;
        public static event Action OnTutorialCompleted;

        private Transform _animSource;
        private Transform _animTarget;
        private float _animTimer;
        private bool _eventsSubscribed;
        private bool _hasCompletedDragStep;
        private bool _hasCompletedBuyStep;

        /// <summary>
        /// Öğretici aktifken savaş sayacını ve düşman dalga üretimini bekletmek için kullanılır.
        /// </summary>
        public static bool IsTutorialBlockingCombat =>
            Instance != null && Instance.isActiveAndEnabled && Instance.IsTutorialActive;

        public static bool IsTutorialCompleted()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentPlayerData != null && SaveManager.Instance.CurrentPlayerData.TutorialCompleted)
                return true;

            return PlayerPrefs.GetInt(TutorialCompletedPrefKey, 0) == 1;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                    return;
                }
            }
            Instance = this;

            EnsureOverlayUI();
            if (guideRoot != null) guideRoot.SetActive(false);
        }

        private void Start()
        {
            WireSkipButton();
            SubscribeEvents();
            EvaluateTutorialState();
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            if (pointerPresenter != null) pointerPresenter.Clear();
        }

        private void SubscribeEvents()
        {
            if (_eventsSubscribed) return;
            _eventsSubscribed = true;

            GameManager.OnBoardSlotsChanged += HandleBoardOrProgressChanged;
            GameManager.OnTowerSpawned += HandleTowerSpawned;
            GameManager.OnTowersMerged += HandleTowersMerged;
            GameManager.OnPhaseChanged += HandlePhaseChanged;
            ActionAreaController.OnTowerPurchased += HandleTowerPurchased;
            CurrencyManager.OnRunGoldChanged += HandleRunGoldChanged;
            SaveManager.OnAnyPlayerDataLoaded += HandlePlayerDataLoaded;
            TowerMovementController.OnDragPreviewUpdated += HandleDragStartedOrUpdated;
            TowerMovementController.OnDragPreviewCleared += HandleDragEnded;
            PauseMenuController.OnPauseOpened += HandlePauseOpened;
            PauseMenuController.OnPauseClosed += HandlePauseClosed;
        }

        private void UnsubscribeEvents()
        {
            if (!_eventsSubscribed) return;
            _eventsSubscribed = false;

            GameManager.OnBoardSlotsChanged -= HandleBoardOrProgressChanged;
            GameManager.OnTowerSpawned -= HandleTowerSpawned;
            GameManager.OnTowersMerged -= HandleTowersMerged;
            GameManager.OnPhaseChanged -= HandlePhaseChanged;
            ActionAreaController.OnTowerPurchased -= HandleTowerPurchased;
            CurrencyManager.OnRunGoldChanged -= HandleRunGoldChanged;
            SaveManager.OnAnyPlayerDataLoaded -= HandlePlayerDataLoaded;
            TowerMovementController.OnDragPreviewUpdated -= HandleDragStartedOrUpdated;
            TowerMovementController.OnDragPreviewCleared -= HandleDragEnded;
            PauseMenuController.OnPauseOpened -= HandlePauseOpened;
            PauseMenuController.OnPauseClosed -= HandlePauseClosed;
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipTutorial);
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (pointerPresenter != null && pointerPresenter.HasValidVisuals)
                return;

            if (!IsTutorialActive || handPointerRect == null || _animSource == null)
                return;

            _animTimer += Time.unscaledDeltaTime;
            float duration = Mathf.Max(0.4f, handSlideDuration);
            float t = (_animTimer % duration) / duration;
            float eased = Mathf.SmoothStep(0f, 1f, t);

            if (_animTarget != null)
            {
                handPointerRect.position = Vector3.Lerp(_animSource.position, _animTarget.position, eased);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                handPointerRect.localScale = new Vector3(pulse, pulse, 1f);
            }
            else
            {
                float bob = Mathf.Sin(t * Mathf.PI * 2f) * 14f;
                handPointerRect.position = _animSource.position;
                handPointerRect.anchoredPosition += new Vector2(0f, 24f + bob);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.10f;
                handPointerRect.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

        public void SetReferences(GameObject root, RectTransform handRect, TextMeshProUGUI txt, Button skipBtn)
        {
            if (skipButton != null) skipButton.onClick.RemoveListener(SkipTutorial);
            guideRoot = root;
            handPointerRect = handRect;
            promptText = txt;
            skipButton = skipBtn;
            if (pointerPresenter == null && guideRoot != null)
            {
                pointerPresenter = guideRoot.GetComponentInChildren<TutorialPointerPresenter>(true);
            }
            WireSkipButton();
        }

        public void SetPointerPresenter(TutorialPointerPresenter presenter)
        {
            pointerPresenter = presenter;
        }

        public void SetOverlayPrefab(GameObject prefab)
        {
            overlayPrefab = prefab;
        }

        public TutorialPointerPresenter PointerPresenter => pointerPresenter;

        private void WireSkipButton()
        {
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipTutorial);
                skipButton.onClick.AddListener(SkipTutorial);
            }
        }

        private void HandlePlayerDataLoaded(SaveSystem.Models.PlayerData data)
        {
            if (this == null) return;
            EvaluateTutorialState();
        }

        private void HandleTowerSpawned(Tower _)
        {
            if (this == null) return;
            EvaluateTutorialState();
        }

        private void HandleRunGoldChanged(int _, int __)
        {
            if (this == null) return;
            EvaluateTutorialState();
        }

        private void HandleBoardOrProgressChanged()
        {
            if (this == null) return;
            EvaluateTutorialState();
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (this == null) return;
            if (phase == GamePhase.Victory || phase == GamePhase.Defeat)
            {
                HideGuide();
                return;
            }

            EvaluateTutorialState();
        }

        private void HandleDragStartedOrUpdated(Tower _, Transform __, Transform ___, GameManager.MergePreviewInfo? ____)
        {
            if (this == null) return;
            if (pointerPresenter != null)
            {
                pointerPresenter.SetDragHidden(true);
            }
        }

        private void HandleDragEnded()
        {
            if (this == null) return;
            if (pointerPresenter != null)
            {
                pointerPresenter.SetDragHidden(false);
            }
            EvaluateTutorialState();
        }

        private void HandlePauseOpened()
        {
            if (this == null) return;
            if (pointerPresenter != null)
            {
                pointerPresenter.SetPaused(true);
            }
        }

        private void HandlePauseClosed()
        {
            if (this == null) return;
            if (pointerPresenter != null)
            {
                pointerPresenter.SetPaused(false);
            }
            EvaluateTutorialState();
        }

        private void HandleTowerPurchased(Tower _)
        {
            if (this == null) return;
            _hasCompletedBuyStep = true;
            if (CurrentStep == MicroTutorialStep.BuyFirstTower)
            {
                SaveTutorialProgress(MicroTutorialStep.MergeMatchingTowers, completed: false);
            }
            EvaluateTutorialState();
        }

        private void HandleTowersMerged(Tower source, Tower target, Tower merged)
        {
            if (this == null) return;
            if (CurrentStep == MicroTutorialStep.MergeMatchingTowers ||
                (GameManager.Instance != null && GameManager.Instance.CurrentLevelNumber <= 2))
            {
                CompleteTutorial();
            }
        }

        /// <summary>
        /// Mevcut bölüm ve tahta durumuna göre Seviye 1–2 mikro-öğretici adımını değerlendirir:
        /// Kesin sıra: Adım 1 (Sürükle) -> Adım 2 (Satın Al) -> Adım 3 (Birleştir).
        /// </summary>
        public void EvaluateTutorialState()
        {
            if (this == null) return;
            SubscribeEvents();
            if (IsTutorialCompleted())
            {
                CurrentStep = MicroTutorialStep.Completed;
                HideGuide();
                return;
            }

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentLevelNumber > 2 ||
                gm.CurrentPhase == GamePhase.Victory ||
                gm.CurrentPhase == GamePhase.Defeat)
            {
                HideGuide();
                return;
            }

            EnsureOverlayUI();

            bool hasActiveTower = HasAnyActiveCombatTower(gm);
            if (hasActiveTower)
            {
                _hasCompletedDragStep = true;
            }

            // ADIM 1: Aktif savaş slotlarında hiç kule yoksa mutlaka önce DragToActiveSlot göster
            if (!_hasCompletedDragStep && !hasActiveTower)
            {
                if (gm.TryFindFirstGridTowerAndEmptyActiveSlot(out Tower gridTower, out Transform emptyActiveSlot))
                {
                    ActivateStep(
                        MicroTutorialStep.DragToActiveSlot,
                        gridTower.transform,
                        emptyActiveSlot,
                        "1/3: Kuleyi üstteki savunma hattına sürükle!");
                    return;
                }
            }

            // ADIM 2: Kule aktif slota konduysa ve henüz satın alma yapılmadıysa (yeterli RunGold varsa) BuyFirstTower göster
            if (_hasCompletedDragStep && !_hasCompletedBuyStep &&
                ActionAreaController.Instance != null &&
                ActionAreaController.Instance.BuyTowerBtn != null &&
                CurrencyManager.Instance != null &&
                CurrencyManager.Instance.CurrentRunGold >= ActionAreaController.Instance.TowerPrice &&
                gm.GetEmptyGridSlot() != null)
            {
                ActivateStep(
                    MicroTutorialStep.BuyFirstTower,
                    ActionAreaController.Instance.BuyTowerBtn.transform,
                    null,
                    "2/3: Yeni kule almak için Satın Al'a dokun!");
                return;
            }

            // ADIM 3: Adım 1 (ve varsa Adım 2) geçildikten sonra tahtada eşleşebilir çift varsa Merge göster
            if (_hasCompletedDragStep && gm.TryFindMergeablePair(out Tower mergeA, out Tower mergeB))
            {
                ActivateStep(
                    MicroTutorialStep.MergeMatchingTowers,
                    mergeA.transform,
                    mergeB.transform,
                    "3/3: Aynı kuleleri üst üste sürükleyip birleştir!");
                return;
            }

            HideGuide();
        }

        private static bool HasAnyActiveCombatTower(GameManager gm)
        {
            if (gm == null || gm.ActiveSlots == null) return false;

            for (int i = 0; i < gm.ActiveSlots.Count; i++)
            {
                Transform s = gm.ActiveSlots[i];
                if (s != null && !gm.IsActiveSlotDestroyed(i) && !gm.IsSlotEmpty(s))
                {
                    return true;
                }
            }
            return false;
        }

        private void ActivateStep(MicroTutorialStep step, Transform source, Transform target, string message)
        {
            bool stepChanged = CurrentStep != step;
            CurrentStep = step;
            _animSource = source;
            _animTarget = target;

            if (guideRoot != null)
            {
                guideRoot.SetActive(true);
                guideRoot.transform.SetAsLastSibling();
            }

            if (pointerPresenter == null && guideRoot != null)
            {
                pointerPresenter = guideRoot.GetComponentInChildren<TutorialPointerPresenter>(true);
            }

            bool usePresenter = pointerPresenter != null && pointerPresenter.HasValidVisuals;
            if (usePresenter)
            {
                if (handPointerRect != null) handPointerRect.gameObject.SetActive(false);
                pointerPresenter.Show(step, source, target, handSlideDuration);
            }
            else
            {
                if (pointerPresenter != null) pointerPresenter.Clear();
                if (handPointerRect != null)
                {
                    handPointerRect.gameObject.SetActive(source != null);
                }
            }

            if (promptText != null)
            {
                promptText.text = message;
            }

            if (stepChanged)
            {
                _animTimer = 0f;
                SaveTutorialProgress(step, completed: false);
                OnTutorialStepChanged?.Invoke(step);
            }
        }

        private void HideGuide()
        {
            if (pointerPresenter != null) pointerPresenter.Clear();
            if (guideRoot != null) guideRoot.SetActive(false);
            _animSource = null;
            _animTarget = null;
        }

        /// <summary>
        /// Öğreticiyi kalıcı olarak atlar; savaş akışını durdurmaz.
        /// </summary>
        public void SkipTutorial()
        {
            CompleteTutorial();
        }

        public void CompleteTutorial()
        {
            if (CurrentStep == MicroTutorialStep.Completed)
            {
                HideGuide();
                return;
            }

            CurrentStep = MicroTutorialStep.Completed;
            SaveTutorialProgress(MicroTutorialStep.Completed, completed: true);
            HideGuide();
            OnTutorialStepChanged?.Invoke(MicroTutorialStep.Completed);
            OnTutorialCompleted?.Invoke();
        }

        public static void ResetTutorialProgressForTesting()
        {
            PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);
            PlayerPrefs.DeleteKey(TutorialStepPrefKey);
            PlayerPrefs.Save();

            if (Instance != null)
            {
                Instance._hasCompletedDragStep = false;
                Instance._hasCompletedBuyStep = false;
                Instance.CurrentStep = MicroTutorialStep.None;
            }

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentPlayerData != null)
            {
                SaveManager.Instance.CurrentPlayerData.TutorialCompleted = false;
                SaveManager.Instance.CurrentPlayerData.TutorialStep = 0;
            }
        }

        private static void SaveTutorialProgress(MicroTutorialStep step, bool completed)
        {
            PlayerPrefs.SetInt(TutorialStepPrefKey, (int)step);
            if (completed)
            {
                PlayerPrefs.SetInt(TutorialCompletedPrefKey, 1);
            }
            PlayerPrefs.Save();

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentPlayerData != null)
            {
                SaveManager.Instance.CurrentPlayerData.TutorialStep = (int)step;
                if (completed)
                {
                    SaveManager.Instance.CurrentPlayerData.TutorialCompleted = true;
                }
            }
        }

        private void EnsureOverlayUI()
        {
            if (guideRoot != null)
            {
                if (pointerPresenter == null)
                {
                    pointerPresenter = guideRoot.GetComponentInChildren<TutorialPointerPresenter>(true);
                }
                return;
            }

            if (overlayPrefab != null)
            {
                GameObject instance = Instantiate(overlayPrefab, transform, false);
                instance.name = overlayPrefab.name;
                guideRoot = instance;
                pointerPresenter = instance.GetComponentInChildren<TutorialPointerPresenter>(true);

                Transform promptTr = instance.transform.Find("PromptBanner/PromptText");
                if (promptTr != null) promptText = promptTr.GetComponent<TextMeshProUGUI>();

                Transform skipTr = instance.transform.Find("PromptBanner/SkipTutorialBtn");
                if (skipTr != null) skipButton = skipTr.GetComponent<Button>();

                Transform fallbackHandTr = instance.transform.Find("FallbackHandPointer");
                if (fallbackHandTr != null) handPointerRect = fallbackHandTr.GetComponent<RectTransform>();

                WireSkipButton();
                return;
            }

            guideRoot = new GameObject("MicroTutorialOverlay", typeof(RectTransform), typeof(CanvasGroup));
            guideRoot.transform.SetParent(transform, false);
            RectTransform rootRt = guideRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Kök üzerinde raycast yakalanmaz; sadece SkipTutorialBtn tıklanabilir
            CanvasGroup rootCg = guideRoot.GetComponent<CanvasGroup>();
            rootCg.blocksRaycasts = true;
            rootCg.interactable = true;

            // Üst/Orta Yönlendirme Bandı (raycastTarget = false olduğu için oyunu engellemez)
            GameObject bannerObj = new GameObject("PromptBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            bannerObj.transform.SetParent(guideRoot.transform, false);
            RectTransform bannerRt = bannerObj.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.10f, 0.78f);
            bannerRt.anchorMax = new Vector2(0.90f, 0.85f);
            bannerRt.offsetMin = Vector2.zero;
            bannerRt.offsetMax = Vector2.zero;

            Image bannerImg = bannerObj.GetComponent<Image>();
            bannerImg.color = new Color(0.08f, 0.14f, 0.24f, 0.90f);
            bannerImg.raycastTarget = false;

            GameObject textObj = new GameObject("PromptText", typeof(RectTransform), typeof(CanvasRenderer));
            textObj.transform.SetParent(bannerObj.transform, false);
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = new Vector2(0.82f, 1f);
            textRt.offsetMin = new Vector2(14f, 6f);
            textRt.offsetMax = new Vector2(-8f, -6f);

            promptText = textObj.AddComponent<TextMeshProUGUI>();
            promptText.alignment = TextAlignmentOptions.Center;
            promptText.fontSize = 24f;
            promptText.fontSizeMin = 14f;
            promptText.fontSizeMax = 28f;
            promptText.enableAutoSizing = true;
            promptText.fontStyle = FontStyles.Bold;
            promptText.color = new Color(1f, 0.94f, 0.68f, 1f);
            promptText.raycastTarget = false;

            // Atla (Skip) Butonu — yalnızca bu buton tıklanabilir
            GameObject skipObj = new GameObject("SkipTutorialBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            skipObj.transform.SetParent(bannerObj.transform, false);
            RectTransform skipRt = skipObj.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(0.83f, 0.14f);
            skipRt.anchorMax = new Vector2(0.98f, 0.86f);
            skipRt.offsetMin = Vector2.zero;
            skipRt.offsetMax = Vector2.zero;

            Image skipImg = skipObj.GetComponent<Image>();
            skipImg.color = new Color(0.82f, 0.28f, 0.24f, 0.95f);

            skipButton = skipObj.GetComponent<Button>();
            WireSkipButton();

            GameObject skipTextObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer));
            skipTextObj.transform.SetParent(skipObj.transform, false);
            RectTransform skipTextRt = skipTextObj.GetComponent<RectTransform>();
            skipTextRt.anchorMin = Vector2.zero;
            skipTextRt.anchorMax = Vector2.one;
            skipTextRt.offsetMin = Vector2.zero;
            skipTextRt.offsetMax = Vector2.zero;

            var skipTmp = skipTextObj.AddComponent<TextMeshProUGUI>();
            skipTmp.text = "Atla";
            skipTmp.alignment = TextAlignmentOptions.Center;
            skipTmp.fontSize = 20f;
            skipTmp.fontStyle = FontStyles.Bold;
            skipTmp.color = Color.white;
            skipTmp.raycastTarget = false;

            // El / Ok İşaretçisi (Tıklamayı engellemez)
            GameObject handObj = new GameObject("HandPointer", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            handObj.transform.SetParent(guideRoot.transform, false);
            handPointerRect = handObj.GetComponent<RectTransform>();
            handPointerRect.sizeDelta = new Vector2(72f, 72f);

            Image handImg = handObj.GetComponent<Image>();
            handImg.color = new Color(1f, 0.88f, 0.22f, 0.96f);
            handImg.raycastTarget = false;

            CanvasGroup handCg = handObj.GetComponent<CanvasGroup>();
            handCg.blocksRaycasts = false;

            GameObject arrowTextObj = new GameObject("ArrowGlyph", typeof(RectTransform), typeof(CanvasRenderer));
            arrowTextObj.transform.SetParent(handObj.transform, false);
            RectTransform arrowRt = arrowTextObj.GetComponent<RectTransform>();
            arrowRt.anchorMin = Vector2.zero;
            arrowRt.anchorMax = Vector2.one;
            arrowRt.offsetMin = Vector2.zero;
            arrowRt.offsetMax = Vector2.zero;

            var arrowTmp = arrowTextObj.AddComponent<TextMeshProUGUI>();
            arrowTmp.text = "▲";
            arrowTmp.alignment = TextAlignmentOptions.Center;
            arrowTmp.fontSize = 36f;
            arrowTmp.fontStyle = FontStyles.Bold;
            arrowTmp.color = new Color(0.12f, 0.14f, 0.20f, 1f);
            arrowTmp.raycastTarget = false;
        }
    }
}
