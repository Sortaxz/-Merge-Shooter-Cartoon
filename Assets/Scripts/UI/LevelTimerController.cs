using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace UI
{
    /// <summary>
    /// Savaş evresindeki bölüm süresini (Time Limit) gösteren, süre azaldıkça gerilim/nabız efekti veren
    /// ve sürenin tükenmesini yöneten TopBar süre sayacı kontrolcüsü.
    /// Tüm UI bileşenleri Unity Editöründe serialize edilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class LevelTimerController : MonoBehaviour
    {
        public static LevelTimerController Instance { get; private set; }

        [Header("UI Referansları (Editörden Atanır)")]
        [Tooltip("Geri sayım süresini gösteren TextMeshProUGUI bileşeni.")]
        [SerializeField] private TextMeshProUGUI timerText;
        [Tooltip("Saat / Kum saati ikonu.")]
        [SerializeField] private Image timerIcon;
        [Tooltip("Sürenin tükenişini gösteren dairesel veya yatay dolgu barı.")]
        [SerializeField] private Image fillBar;
        [Tooltip("Nabız / Titreme animasyonunun uygulanacağı ana panel RectTransform.")]
        [SerializeField] private RectTransform punchTarget;

        [Header("Renk & Kritik Eşik Ayarları")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color(1f, 0.75f, 0.2f, 1f);
        [SerializeField] private Color criticalColor = new Color(1f, 0.25f, 0.25f, 1f);
        [Tooltip("Kritik gerilim modunun başlayacağı son saniye eşiği.")]
        [SerializeField] private float criticalThreshold = 10f;

        private float _totalDuration = 60f;
        private float _remainingTime = 60f;
        private bool _isCritical = false;
        private Coroutine _pulseCoroutine;
        private Vector3 _originalScale = Vector3.one;
        private int _lastDisplayedSeconds = -1;

        public TextMeshProUGUI TimerText
        {
            get => timerText;
            set => timerText = value;
        }

        public Image TimerIcon
        {
            get => timerIcon;
            set => timerIcon = value;
        }

        public Image FillBar
        {
            get => fillBar;
            set => fillBar = value;
        }

        public RectTransform PunchTarget
        {
            get => punchTarget;
            set => punchTarget = value;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (punchTarget == null)
            {
                punchTarget = GetComponent<RectTransform>();
            }
            if (punchTarget != null)
            {
                _originalScale = punchTarget.localScale;
            }
        }

        /// <summary>
        /// Seviye başladığında toplam süreyi ve sayaç durumunu sıfırlar.
        /// </summary>
        public void InitializeTimer(float totalSeconds)
        {
            _totalDuration = Mathf.Max(1f, totalSeconds);
            _remainingTime = _totalDuration;
            _isCritical = false;
            _lastDisplayedSeconds = -1;

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }

            if (punchTarget != null)
            {
                punchTarget.localScale = _originalScale;
            }

            UpdateDisplay(_remainingTime);
        }

        /// <summary>
        /// Kalan süreyi günceller ve UI'a yansıtır.
        /// </summary>
        public void UpdateRemainingTime(float currentRemainingSeconds)
        {
            _remainingTime = Mathf.Max(0f, currentRemainingSeconds);
            UpdateDisplay(_remainingTime);

            // Son 10 saniye gerilim (Clutch) modu
            if (_remainingTime <= criticalThreshold && !_isCritical && _remainingTime > 0f)
            {
                _isCritical = true;
                if (gameObject.activeInHierarchy)
                {
                    if (_pulseCoroutine != null) StopCoroutine(_pulseCoroutine);
                    _pulseCoroutine = StartCoroutine(CriticalPulseCoroutine());
                }
            }
            else if (_remainingTime > criticalThreshold && _isCritical)
            {
                _isCritical = false;
                if (_pulseCoroutine != null)
                {
                    StopCoroutine(_pulseCoroutine);
                    _pulseCoroutine = null;
                }
                if (punchTarget != null) punchTarget.localScale = _originalScale;
            }
        }

        private void UpdateDisplay(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            if (s != _lastDisplayedSeconds)
            {
                _lastDisplayedSeconds = s;
                int min = s / 60;
                int sec = s % 60;

                if (timerText != null)
                {
                    timerText.text = $"{min:00}:{sec:00}";

                    if (_isCritical)
                    {
                        timerText.color = criticalColor;
                    }
                    else if (seconds <= criticalThreshold * 2f)
                    {
                        timerText.color = warningColor;
                    }
                    else
                    {
                        timerText.color = normalColor;
                    }
                }
            }

            if (fillBar != null && _totalDuration > 0f)
            {
                fillBar.fillAmount = Mathf.Clamp01(seconds / _totalDuration);
                fillBar.color = _isCritical ? criticalColor : normalColor;
            }

            if (timerIcon != null)
            {
                timerIcon.color = _isCritical ? criticalColor : normalColor;
            }
        }

        private IEnumerator CriticalPulseCoroutine()
        {
            while (_isCritical && _remainingTime > 0f)
            {
                // Kalp atışı / nabız ritmi
                float elapsed = 0f;
                float cycle = 0.5f;

                while (elapsed < cycle)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / cycle;
                    float wave = Mathf.Sin(t * Mathf.PI);
                    if (punchTarget != null)
                    {
                        punchTarget.localScale = _originalScale * (1f + wave * 0.18f);
                    }
                    yield return null;
                }

                if (punchTarget != null)
                {
                    punchTarget.localScale = _originalScale;
                }
                yield return new WaitForSeconds(0.15f);
            }

            if (punchTarget != null)
            {
                punchTarget.localScale = _originalScale;
            }
            _pulseCoroutine = null;
        }

        public void SetReferences(TextMeshProUGUI txt, Image icon, Image fill, RectTransform target)
        {
            timerText = txt;
            timerIcon = icon;
            fillBar = fill;
            punchTarget = target;
            if (punchTarget != null)
            {
                _originalScale = punchTarget.localScale;
            }
        }
    }
}
