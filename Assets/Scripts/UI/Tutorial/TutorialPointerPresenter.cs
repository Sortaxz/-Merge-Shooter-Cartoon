using UnityEngine;
using UnityEngine.UI;

namespace UI.Tutorial
{
    /// <summary>
    /// Adım 10A: CraftPix Type 2 el/ok/halka görsellerini mevcut MicroTutorialController
    /// hedeflerine göre sunan görsel işaretçi bileşeni.
    /// Görev durumu, kayıt veya savaş engeli yönetmez; yalnızca görsel sunum yapar.
    /// </summary>
    [DisallowMultipleComponent]
    public class TutorialPointerPresenter : MonoBehaviour
    {
        [Header("Kök & Katman Referansları")]
        [SerializeField] private RectTransform pointerLayerRect;
        [SerializeField] private CanvasGroup pointerCanvasGroup;

        [Header("İşaretçi Parçaları")]
        [SerializeField] private RectTransform handTipPivot;
        [SerializeField] private Image handNormalImage;
        [SerializeField] private Image handPressedImage;
        [SerializeField] private RectTransform arrowRect;
        [SerializeField] private Image arrowImage;
        [SerializeField] private RectTransform circleRect;
        [SerializeField] private Image circleImage;

        [Header("Animasyon Ayarları")]
        [SerializeField] private float slideDuration = 1.15f;
        [SerializeField] private float tapCycleDuration = 0.72f;
        [SerializeField] private float motionIntensity = 1f;

        private MicroTutorialStep _currentStep = MicroTutorialStep.None;
        private Transform _source;
        private Transform _target;
        private bool _isVisible;
        private bool _isDragHidden;
        private bool _isPaused;
        private float _animTimer;
        private Canvas _rootCanvas;

        public bool HasValidVisuals =>
            pointerLayerRect != null &&
            handTipPivot != null &&
            handNormalImage != null &&
            handNormalImage.sprite != null;

        public bool IsPointerVisiblyShown =>
            _isVisible && !_isDragHidden && !_isPaused && _source != null && HasValidVisuals;

        public float MotionIntensity
        {
            get => motionIntensity;
            set => motionIntensity = Mathf.Clamp(value, 0.25f, 1.5f);
        }

        private void Awake()
        {
            EnsureNonBlockingRaycasts();
            ApplyVisibility();
        }

        public void ConfigureReferences(
            RectTransform layerRect,
            CanvasGroup canvasGroup,
            RectTransform tipPivot,
            Image normalHand,
            Image pressedHand,
            RectTransform arrowTransform,
            Image arrowImg,
            RectTransform circleTransform,
            Image circleImg)
        {
            pointerLayerRect = layerRect;
            pointerCanvasGroup = canvasGroup;
            handTipPivot = tipPivot;
            handNormalImage = normalHand;
            handPressedImage = pressedHand;
            arrowRect = arrowTransform;
            arrowImage = arrowImg;
            circleRect = circleTransform;
            circleImage = circleImg;

            EnsureNonBlockingRaycasts();
            ApplyVisibility();
        }

        public void Show(MicroTutorialStep step, Transform source, Transform target, float customSlideDuration = -1f)
        {
            if (customSlideDuration > 0.25f)
            {
                slideDuration = customSlideDuration;
            }

            bool stepOrTargetChanged = _currentStep != step || _source != source || _target != target;
            _currentStep = step;
            _source = source;
            _target = target;
            _isVisible = source != null && step != MicroTutorialStep.None && step != MicroTutorialStep.Completed;

            if (stepOrTargetChanged)
            {
                _animTimer = 0f;
            }

            EnsureNonBlockingRaycasts();
            ApplyVisibility();
            if (IsPointerVisiblyShown)
            {
                UpdateVisualPositions(0f);
            }
        }

        public void Clear()
        {
            _currentStep = MicroTutorialStep.None;
            _source = null;
            _target = null;
            _isVisible = false;
            _animTimer = 0f;
            ApplyVisibility();
        }

        public void SetDragHidden(bool isDragging)
        {
            if (_isDragHidden == isDragging) return;
            _isDragHidden = isDragging;
            ApplyVisibility();
        }

        public void SetPaused(bool isPaused)
        {
            if (_isPaused == isPaused) return;
            _isPaused = isPaused;
            ApplyVisibility();
        }

        private void LateUpdate()
        {
            if (!_isVisible || _isDragHidden || _isPaused)
                return;

            if (_source == null)
            {
                Clear();
                return;
            }

            if (!HasValidVisuals)
                return;

            _animTimer += Time.unscaledDeltaTime;
            UpdateVisualPositions(_animTimer);
        }

        private void UpdateVisualPositions(float timer)
        {
            if (!TryGetLocalPosition(_source, out Vector2 sourceLocal))
            {
                ApplyVisibility(forceHide: true);
                return;
            }

            Vector2 targetLocal = sourceLocal;
            bool hasTarget = _target != null && TryGetLocalPosition(_target, out targetLocal);
            if (!hasTarget)
            {
                targetLocal = sourceLocal;
            }

            if (hasTarget && (_currentStep == MicroTutorialStep.DragToActiveSlot || _currentStep == MicroTutorialStep.MergeMatchingTowers))
            {
                UpdateDragVisuals(sourceLocal, targetLocal, timer);
            }
            else
            {
                UpdateTapVisuals(sourceLocal, timer);
            }
        }

        private void UpdateDragVisuals(Vector2 sourceLocal, Vector2 targetLocal, float timer)
        {
            float duration = Mathf.Max(0.4f, slideDuration);
            float t = (timer % duration) / duration;

            // 0.00..0.18: kaynakta basış, 0.18..0.78: hedefe sürükle, 0.78..1.00: hedefte vurgu
            Vector2 handPos;
            bool showPressed;
            float handScale = 1f;

            if (t < 0.18f)
            {
                float pressT = t / 0.18f;
                handPos = sourceLocal;
                showPressed = pressT > 0.35f;
                handScale = Mathf.Lerp(1.06f, 0.94f, pressT);
            }
            else if (t < 0.78f)
            {
                float slideT = Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.60f);
                handPos = Vector2.Lerp(sourceLocal, targetLocal, slideT);
                showPressed = true;
                handScale = 0.96f;
            }
            else
            {
                float releaseT = (t - 0.78f) / 0.22f;
                handPos = targetLocal;
                showPressed = false;
                handScale = Mathf.Lerp(0.96f, 1.05f, releaseT);
            }

            handTipPivot.anchoredPosition = handPos;
            handTipPivot.localScale = new Vector3(handScale, handScale, 1f);
            handTipPivot.localEulerAngles = new Vector3(0f, 0f, showPressed ? 8f : 0f);
            SetHandPose(pressed: showPressed);

            // Ok: kaynak -> hedef yönü ve mesafesi (yön okunu ortada/hedefe dönük tut)
            if (arrowRect != null)
            {
                Vector2 delta = targetLocal - sourceLocal;
                float dist = delta.magnitude;
                bool showArrow = dist > 24f;
                arrowRect.gameObject.SetActive(showArrow);
                if (showArrow)
                {
                    arrowRect.anchoredPosition = (sourceLocal + targetLocal) * 0.5f;
                    float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                    arrowRect.localEulerAngles = new Vector3(0f, 0f, angle);

                    float arrowWidth = Mathf.Clamp(dist * 0.72f, 90f, 280f);
                    arrowRect.sizeDelta = new Vector2(arrowWidth, arrowWidth * (150f / 404f));

                    if (arrowImage != null)
                    {
                        float alpha = 0.68f + 0.27f * Mathf.Sin(t * Mathf.PI * 2f);
                        Color c = arrowImage.color;
                        c.a = alpha;
                        arrowImage.color = c;
                    }
                }
            }

            // Halka: hedef slot/kule üzerinde nabız
            if (circleRect != null)
            {
                circleRect.gameObject.SetActive(true);
                circleRect.anchoredPosition = targetLocal;
                float pulse = 0.88f + 0.18f * Mathf.Sin(t * Mathf.PI * 2f) * motionIntensity;
                circleRect.localScale = new Vector3(pulse, pulse, 1f);
                if (circleImage != null)
                {
                    Color c = circleImage.color;
                    c.a = 0.55f + 0.35f * Mathf.Sin(t * Mathf.PI);
                    circleImage.color = c;
                }
            }
        }

        private void UpdateTapVisuals(Vector2 targetLocal, float timer)
        {
            float duration = Mathf.Max(0.4f, tapCycleDuration);
            float t = (timer % duration) / duration;
            bool pressed = t >= 0.38f && t <= 0.78f;

            float bob = Mathf.Sin(t * Mathf.PI * 2f) * 6f * motionIntensity;
            handTipPivot.anchoredPosition = targetLocal + new Vector2(0f, pressed ? -3f : bob);
            float scale = pressed ? 0.90f : 1.02f;
            handTipPivot.localScale = new Vector3(scale, scale, 1f);
            handTipPivot.localEulerAngles = new Vector3(0f, 0f, pressed ? 10f : 0f);
            SetHandPose(pressed);

            if (arrowRect != null)
            {
                arrowRect.gameObject.SetActive(false);
            }

            if (circleRect != null)
            {
                circleRect.gameObject.SetActive(true);
                circleRect.anchoredPosition = targetLocal;
                float ringScale = 0.80f + 0.30f * t * motionIntensity;
                circleRect.localScale = new Vector3(ringScale, ringScale, 1f);
                if (circleImage != null)
                {
                    Color c = circleImage.color;
                    c.a = Mathf.Lerp(0.88f, 0.22f, t);
                    circleImage.color = c;
                }
            }
        }

        private void SetHandPose(bool pressed)
        {
            // Hand1.png tam el görselidir; Hand2.png yalnızca Spine parmak katmanı olduğu için
            // tek başına gösterilmez. Basış hissi eğim ve ölçek animasyonu ile verilir.
            if (handNormalImage != null && !handNormalImage.gameObject.activeSelf)
            {
                handNormalImage.gameObject.SetActive(true);
            }
            if (handPressedImage != null && handPressedImage.gameObject.activeSelf)
            {
                handPressedImage.gameObject.SetActive(false);
            }
        }

        private bool TryGetLocalPosition(Transform target, out Vector2 localPos)
        {
            localPos = Vector2.zero;
            if (target == null || pointerLayerRect == null) return false;

            if (_rootCanvas == null)
            {
                _rootCanvas = GetComponentInParent<Canvas>();
                if (_rootCanvas != null && _rootCanvas.rootCanvas != null)
                {
                    _rootCanvas = _rootCanvas.rootCanvas;
                }
            }

            Camera uiCam = null;
            if (_rootCanvas != null && _rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                uiCam = _rootCanvas.worldCamera != null ? _rootCanvas.worldCamera : Camera.main;
            }

            Vector2 screenPos;
            if (target is RectTransform rt)
            {
                screenPos = RectTransformUtility.WorldToScreenPoint(uiCam, rt.TransformPoint(rt.rect.center));
            }
            else
            {
                Camera worldCam = uiCam != null ? uiCam : Camera.main;
                screenPos = worldCam != null
                    ? (Vector2)worldCam.WorldToScreenPoint(target.position)
                    : new Vector2(target.position.x, target.position.y);
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(pointerLayerRect, screenPos, uiCam, out localPos);
        }

        private void ApplyVisibility(bool forceHide = false)
        {
            bool show = !forceHide && IsPointerVisiblyShown;
            if (pointerLayerRect != null && pointerLayerRect.gameObject != gameObject)
            {
                pointerLayerRect.gameObject.SetActive(show);
            }
            else
            {
                if (handTipPivot != null) handTipPivot.gameObject.SetActive(show);
                if (arrowRect != null) arrowRect.gameObject.SetActive(show && _target != null);
                if (circleRect != null) circleRect.gameObject.SetActive(show);
            }

            if (pointerCanvasGroup != null)
            {
                pointerCanvasGroup.alpha = show ? 1f : 0f;
                pointerCanvasGroup.blocksRaycasts = false;
                pointerCanvasGroup.interactable = false;
            }
        }

        private void EnsureNonBlockingRaycasts()
        {
            if (pointerCanvasGroup != null)
            {
                pointerCanvasGroup.blocksRaycasts = false;
                pointerCanvasGroup.interactable = false;
            }

            if (handNormalImage != null) { handNormalImage.raycastTarget = false; handNormalImage.preserveAspect = true; }
            if (handPressedImage != null) { handPressedImage.raycastTarget = false; handPressedImage.preserveAspect = true; }
            if (arrowImage != null) { arrowImage.raycastTarget = false; arrowImage.preserveAspect = true; }
            if (circleImage != null) { circleImage.raycastTarget = false; circleImage.preserveAspect = true; }
        }
    }
}
