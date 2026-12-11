using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game;

namespace UI
{
    /// <summary>
    /// NEW-FEATURE-003: Kule sürüklenirken hedef slottaki Merge sonucunu (üst Tier, yeni hasar)
    /// ve kaynak aktif koridor boşalacaksa koridor savunmasız kalma uyarısını gösteren
    /// non-blocking önizleme kontrolcüsü.
    /// </summary>
    [DisallowMultipleComponent]
    public class MergePreviewController : MonoBehaviour
    {
        public static MergePreviewController Instance { get; set; }

        [Header("Merge Önizleme Kartı")]
        [SerializeField] private GameObject mergeBadgeRoot;
        [SerializeField] private Image mergeBadgeBackground;
        [SerializeField] private TextMeshProUGUI mergeBadgeText;

        [Header("Boşalacak Koridor Uyarısı")]
        [SerializeField] private GameObject vacatedLaneRoot;
        [SerializeField] private Image vacatedLaneBackground;
        [SerializeField] private TextMeshProUGUI vacatedLaneText;

        private static readonly Color ValidMergeColor = new Color(0.10f, 0.62f, 0.30f, 0.94f);
        private static readonly Color MaxTierBlockedColor = new Color(0.75f, 0.18f, 0.18f, 0.94f);
        private static readonly Color VacateWarningColor = new Color(0.88f, 0.45f, 0.08f, 0.94f);

        private RectTransform _mergeBadgeRect;
        private RectTransform _vacatedLaneRect;

        public bool IsMergeBadgeVisible => mergeBadgeRoot != null && mergeBadgeRoot.activeSelf;
        public bool IsVacatedWarningVisible => vacatedLaneRoot != null && vacatedLaneRoot.activeSelf;
        public string CurrentMergeBadgeText => mergeBadgeText != null ? mergeBadgeText.text : string.Empty;
        public string CurrentVacatedWarningText => vacatedLaneText != null ? vacatedLaneText.text : string.Empty;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureOverlayElements();
            HideAll();
        }

        private void OnEnable()
        {
            TowerMovementController.OnDragPreviewUpdated += HandleDragPreviewUpdated;
            TowerMovementController.OnDragPreviewCleared += HideAll;
            GameManager.OnPhaseChanged += HandlePhaseChanged;
        }

        private void OnDisable()
        {
            TowerMovementController.OnDragPreviewUpdated -= HandleDragPreviewUpdated;
            TowerMovementController.OnDragPreviewCleared -= HideAll;
            GameManager.OnPhaseChanged -= HandlePhaseChanged;
            HideAll();
        }

        private void OnDestroy()
        {
            TowerMovementController.OnDragPreviewUpdated -= HandleDragPreviewUpdated;
            TowerMovementController.OnDragPreviewCleared -= HideAll;
            GameManager.OnPhaseChanged -= HandlePhaseChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (this == null) return;
            if (phase == GamePhase.Victory || phase == GamePhase.Defeat)
            {
                HideAll();
            }
        }

        public void SetReferences(
            GameObject badgeRoot,
            Image badgeBg,
            TextMeshProUGUI badgeTxt,
            GameObject laneRoot,
            Image laneBg,
            TextMeshProUGUI laneTxt)
        {
            mergeBadgeRoot = badgeRoot;
            mergeBadgeBackground = badgeBg;
            mergeBadgeText = badgeTxt;
            vacatedLaneRoot = laneRoot;
            vacatedLaneBackground = laneBg;
            vacatedLaneText = laneTxt;

            _mergeBadgeRect = mergeBadgeRoot != null ? mergeBadgeRoot.GetComponent<RectTransform>() : null;
            _vacatedLaneRect = vacatedLaneRoot != null ? vacatedLaneRoot.GetComponent<RectTransform>() : null;
            HideAll();
        }

        public void HandleDragPreviewUpdated(
            Tower sourceTower,
            Transform originSlot,
            Transform hoveredSlot,
            GameManager.MergePreviewInfo? previewInfo)
        {
            if (this == null) return;
            EnsureOverlayElements();

            if (!previewInfo.HasValue)
            {
                HideAll();
                return;
            }

            GameManager.MergePreviewInfo info = previewInfo.Value;

            // 1. Merge Sonucu veya Max Tier Rozeti
            if (info.IsValid && info.TargetSlot != null)
            {
                if (mergeBadgeRoot != null)
                {
                    mergeBadgeRoot.SetActive(true);
                    mergeBadgeRoot.transform.SetAsLastSibling();
                }
                if (mergeBadgeBackground != null) mergeBadgeBackground.color = ValidMergeColor;
                if (mergeBadgeText != null)
                {
                    mergeBadgeText.text = $"T{info.CurrentTier}+T{info.CurrentTier} → T{info.NextTier}\nHasar: {info.NextDamage:0}";
                }
                PositionAboveSlot(_mergeBadgeRect, info.TargetSlot, new Vector2(0f, 95f));
            }
            else if (info.IsMaxTierBlocked && info.TargetSlot != null)
            {
                if (mergeBadgeRoot != null)
                {
                    mergeBadgeRoot.SetActive(true);
                    mergeBadgeRoot.transform.SetAsLastSibling();
                }
                if (mergeBadgeBackground != null) mergeBadgeBackground.color = MaxTierBlockedColor;
                if (mergeBadgeText != null)
                {
                    mergeBadgeText.text = $"MAX TIER ({info.CurrentTier})";
                }
                PositionAboveSlot(_mergeBadgeRect, info.TargetSlot, new Vector2(0f, 95f));
            }
            else if (mergeBadgeRoot != null)
            {
                mergeBadgeRoot.SetActive(false);
            }

            // 2. Kaynak Aktif Koridor Boşalma Uyarısı
            if (info.WillVacateActiveLane && info.VacatedLaneIndex >= 0 && info.SourceOriginSlot != null)
            {
                if (vacatedLaneRoot != null)
                {
                    vacatedLaneRoot.SetActive(true);
                    vacatedLaneRoot.transform.SetAsLastSibling();
                }
                if (vacatedLaneBackground != null) vacatedLaneBackground.color = VacateWarningColor;
                if (vacatedLaneText != null)
                {
                    vacatedLaneText.text = $"HAT {info.VacatedLaneIndex + 1} BOŞALIR!";
                }
                PositionAboveSlot(_vacatedLaneRect, info.SourceOriginSlot, new Vector2(0f, 95f));
            }
            else if (vacatedLaneRoot != null)
            {
                vacatedLaneRoot.SetActive(false);
            }
        }

        public void HideAll()
        {
            if (this == null) return;
            if (mergeBadgeRoot != null) mergeBadgeRoot.SetActive(false);
            if (vacatedLaneRoot != null) vacatedLaneRoot.SetActive(false);
        }

        private void PositionAboveSlot(RectTransform badgeRect, Transform slot, Vector2 offset)
        {
            if (badgeRect == null || slot == null) return;
            badgeRect.position = slot.position;
            badgeRect.anchoredPosition += offset;
        }

        private void EnsureOverlayElements()
        {
            if (mergeBadgeRoot == null)
            {
                mergeBadgeRoot = CreateFloatingBadge("MergePreviewBadge", new Vector2(220f, 68f), ValidMergeColor, out mergeBadgeBackground, out mergeBadgeText);
                _mergeBadgeRect = mergeBadgeRoot.GetComponent<RectTransform>();
            }
            else if (_mergeBadgeRect == null)
            {
                _mergeBadgeRect = mergeBadgeRoot.GetComponent<RectTransform>();
            }

            if (vacatedLaneRoot == null)
            {
                vacatedLaneRoot = CreateFloatingBadge("VacatedLaneWarning", new Vector2(210f, 48f), VacateWarningColor, out vacatedLaneBackground, out vacatedLaneText);
                _vacatedLaneRect = vacatedLaneRoot.GetComponent<RectTransform>();
            }
            else if (_vacatedLaneRect == null)
            {
                _vacatedLaneRect = vacatedLaneRoot.GetComponent<RectTransform>();
            }
        }

        private GameObject CreateFloatingBadge(string objName, Vector2 size, Color bgColor, out Image bgImage, out TextMeshProUGUI tmpText)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            bgImage = go.GetComponent<Image>();
            bgImage.color = bgColor;
            bgImage.raycastTarget = false;

            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            GameObject textObj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
            textObj.transform.SetParent(go.transform, false);
            RectTransform trt = textObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 4f);
            trt.offsetMax = new Vector2(-8f, -4f);

            tmpText = textObj.AddComponent<TextMeshProUGUI>();
            tmpText.alignment = TextAlignmentOptions.Center;
            tmpText.fontSize = 20f;
            tmpText.fontSizeMin = 12f;
            tmpText.fontSizeMax = 24f;
            tmpText.enableAutoSizing = true;
            tmpText.fontStyle = FontStyles.Bold;
            tmpText.color = Color.white;
            tmpText.raycastTarget = false;

            return go;
        }
    }
}
