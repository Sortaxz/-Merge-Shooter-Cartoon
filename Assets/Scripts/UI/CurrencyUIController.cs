using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game;

namespace UI
{
    /// <summary>
    /// TopBar üzerindeki CoinBG (veya bakiye alanı) üzerinde altın ve elmas miktarını gösteren,
    /// para eklendiğinde sayacı akıcı artıran ve hedefe ulaşıldığında yaylanma (Punch Scale) efekti veren kontrolcü.
    /// </summary>
    [DisallowMultipleComponent]
    public class CurrencyUIController : MonoBehaviour
    {
        public static CurrencyUIController Instance { get; private set; }

        [Header("UI Referansları")]
        [Tooltip("Altın değerinin yazıldığı TextMeshProUGUI bileşeni. Boş bırakılırsa alt objelerden otomatik aranır veya oluşturulur.")]
        [SerializeField] private TextMeshProUGUI goldText;
        [Tooltip("Altın barı arka plan görseli / Punch animasyonunun uygulanacağı ana transform.")]
        [SerializeField] private RectTransform punchTarget;

        [Header("Sayaç & Animasyon Ayarları")]
        [Tooltip("Sayının akıcı bir şekilde artması için animasyon süresi (Saniye).")]
        [SerializeField] private float countSpeed = 0.5f;
        [Tooltip("Para ulaştığında hedefin büyüme çarpanı.")]
        [SerializeField] private float punchScaleMultiplier = 1.2f;
        [Tooltip("Punch yaylanma süresi (Saniye).")]
        [SerializeField] private float punchDuration = 0.18f;

        private int _displayedGold = 0;
        private Coroutine _countCoroutine;
        private Coroutine _punchCoroutine;
        private Vector3 _originalScale = Vector3.one;

        public RectTransform PunchTarget => punchTarget != null ? punchTarget : (transform as RectTransform);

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

            EnsureTextComponent();
        }

        private void OnEnable()
        {
            CurrencyManager.OnGoldChanged += HandleGoldChanged;

            if (CurrencyManager.Instance != null)
            {
                _displayedGold = CurrencyManager.Instance.CurrentGold;
                UpdateGoldText(_displayedGold);
            }
        }

        private void OnDisable()
        {
            CurrencyManager.OnGoldChanged -= HandleGoldChanged;
        }

        private void Start()
        {
            if (CurrencyManager.Instance != null)
            {
                _displayedGold = CurrencyManager.Instance.CurrentGold;
                UpdateGoldText(_displayedGold);
            }
        }

        /// <summary>
        /// TextMeshProUGUI bileşeni atanmamışsa alt objelerdeki mevcut bileşeni arar.
        /// </summary>
        public void EnsureTextComponent()
        {
            if (goldText == null)
            {
                goldText = GetComponentInChildren<TextMeshProUGUI>(true);
            }
        }

        public void SetReferences(TextMeshProUGUI textComp, RectTransform targetRect)
        {
            goldText = textComp;
            punchTarget = targetRect;
            if (punchTarget != null)
            {
                _originalScale = punchTarget.localScale;
            }
        }

        private void HandleGoldChanged(int newGold, int delta)
        {
            EnsureTextComponent();

            if (delta == 0)
            {
                _displayedGold = newGold;
                UpdateGoldText(_displayedGold);
                return;
            }

            // Sayacı akıcı şekilde hedef değere ulaştır
            if (_countCoroutine != null)
            {
                StopCoroutine(_countCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _countCoroutine = StartCoroutine(AnimateGoldCountCoroutine(newGold));
            }
            else
            {
                _displayedGold = newGold;
                UpdateGoldText(_displayedGold);
            }
        }

        private IEnumerator AnimateGoldCountCoroutine(int targetGold)
        {
            int startVal = _displayedGold;
            float elapsed = 0f;
            float duration = Mathf.Clamp(countSpeed, 0.1f, 1.2f);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-out cubic
                t = 1f - Mathf.Pow(1f - t, 3f);

                _displayedGold = (int)Mathf.Lerp(startVal, targetGold, t);
                UpdateGoldText(_displayedGold);
                yield return null;
            }

            _displayedGold = targetGold;
            UpdateGoldText(_displayedGold);
            _countCoroutine = null;
        }

        private void UpdateGoldText(int value)
        {
            if (goldText != null)
            {
                goldText.text = value.ToString("N0"); // 1,000 formatı
            }
        }

        /// <summary>
        /// Uçan bir altın veya ödül sayaca çarptığında çağrılır. Punch scale yaylanması yapar.
        /// </summary>
        public void TriggerPunch()
        {
            if (!gameObject.activeInHierarchy || punchTarget == null) return;

            if (_punchCoroutine != null)
            {
                StopCoroutine(_punchCoroutine);
            }
            _punchCoroutine = StartCoroutine(PunchScaleCoroutine());
        }

        private IEnumerator PunchScaleCoroutine()
        {
            float halfDuration = punchDuration * 0.5f;
            float elapsed = 0f;
            Vector3 peakScale = _originalScale * punchScaleMultiplier;

            // Büyüme
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / halfDuration;
                punchTarget.localScale = Vector3.Lerp(_originalScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            // Küçülme (orijinal boyuta dönüş)
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / halfDuration;
                punchTarget.localScale = Vector3.Lerp(peakScale, _originalScale, t);
                yield return null;
            }

            punchTarget.localScale = _originalScale;
            _punchCoroutine = null;
        }
    }
}
