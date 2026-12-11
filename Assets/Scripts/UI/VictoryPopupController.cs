using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game;
using Game.Data;

namespace UI
{
    /// <summary>
    /// Seviye başarıyla tamamlandığında ekrana gelen; kazanılan yıldızları (1-3), koridor ve süre bonuslarını,
    /// başarı yüzdesini ve kazanılan toplam ödülü görsel animasyonlarla sunan zafer popup'ı.
    /// Tüm UI bileşenleri Unity Editöründe oluşturulur ve serialize edilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class VictoryPopupController : MonoBehaviour
    {
        private static VictoryPopupController _instance;
        public static VictoryPopupController Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<VictoryPopupController>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Referansları (Editörden Atanır)")]
        [Tooltip("Popup panelinin kök GameObject'i.")]
        [SerializeField] private GameObject popupRoot;
        [Tooltip("Karartma arka planı.")]
        [SerializeField] private Image darkOverlay;
        [Tooltip("Animasyonlu açılacak ana kart RectTransform.")]
        [SerializeField] private RectTransform cardBox;
        [Tooltip("Zafer ana başlığı (Örn: BÖLÜM 1 TEMİZLENDİ!).")]
        [SerializeField] private TextMeshProUGUI titleText;
        [Tooltip("Başarı rütbesi / unvanı (Örn: KUSURSUZ KOMUTAN!).")]
        [SerializeField] private TextMeshProUGUI rankTitleText;
        [Tooltip("3 adet yıldız Image nesnesi (Soldan sağa).")]
        [SerializeField] private Image[] starImages;
        [Tooltip("Aktif (sarı) yıldız sprite'ı.")]
        [SerializeField] private Sprite starFilledSprite;
        [Tooltip("Pasif (boş) yıldız sprite'ı.")]
        [SerializeField] private Sprite starEmptySprite;
        [Tooltip("Başarı yüzdesi metni (Örn: Başarı Oranı: %94).")]
        [SerializeField] private TextMeshProUGUI performanceText;
        [Tooltip("Koridor durumu ve bonusu metni.")]
        [SerializeField] private TextMeshProUGUI lanesInfoText;
        [Tooltip("Kalan süre ve zaman bonusu metni.")]
        [SerializeField] private TextMeshProUGUI timeInfoText;
        [Tooltip("Kazanılan toplam ödül özeti (+250 Altın, +1 Elmas).")]
        [SerializeField] private TextMeshProUGUI rewardSummaryText;
        [Tooltip("Sonraki seviyeye geçiş butonu.")]
        [SerializeField] private Button nextLevelButton;
        [Tooltip("Aynı seviyeyi tekrar deneme butonu.")]
        [SerializeField] private Button retryButton;

        private Coroutine _animateCoroutine;
        private LevelPerformanceResult _lastResult;

        public GameObject PopupRoot => popupRoot;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(this);
                return;
            }
            _instance = this;

            EnsureListeners();

            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        private void EnsureListeners()
        {
            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveListener(OnNextLevelClicked);
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(OnRetryClicked);
                retryButton.onClick.AddListener(OnRetryClicked);
            }
        }

        private void OnDestroy()
        {
            if (nextLevelButton != null) nextLevelButton.onClick.RemoveListener(OnNextLevelClicked);
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
        }

        /// <summary>
        /// Zafer popup'ını seviye başarı ve ödül sonuçlarıyla birlikte animasyonlu olarak açar.
        /// </summary>
        public void ShowVictory(LevelPerformanceResult result)
        {
            if (result == null) return;

            _lastResult = result;
            _instance = this;
            gameObject.SetActive(true);
            if (popupRoot != null)
            {
                popupRoot.SetActive(true);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.PauseGame();
            }
            else
            {
                Time.timeScale = 0f;
            }

            EnsureListeners();

            if (titleText != null)
            {
                titleText.text = $"SEVİYE {result.LevelNumber} TEMİZLENDİ!";
            }

            if (rankTitleText != null)
            {
                rankTitleText.text = result.RankTitle;
            }

            if (performanceText != null)
            {
                performanceText.text = $"Başarı Oranı: %{result.SuccessPercentage:0}";
            }

            if (lanesInfoText != null)
            {
                lanesInfoText.text = $"Sağlam Koridor: {result.IntactLanes} / {result.TotalLanes} (+{result.LaneBonusGold} Altın)";
            }

            if (timeInfoText != null)
            {
                int remMin = Mathf.FloorToInt(result.RemainingTime / 60f);
                int remSec = Mathf.FloorToInt(result.RemainingTime % 60f);
                timeInfoText.text = $"Kalan Süre: {remMin:00}:{remSec:00} (+{result.TimeBonusGold} Altın)";
            }

            if (rewardSummaryText != null)
            {
                string gemStr = result.TotalGemReward > 0 ? $", +{result.TotalGemReward} Elmas" : "";
                string conversionStr = result.ConvertedRunGoldMetaBonus > 0 ? $" (+{result.ConvertedRunGoldMetaBonus} Savaş Dönüşümü)" : "";
                rewardSummaryText.text = $"+{result.TotalGoldReward} Meta Altın{conversionStr}{gemStr}";
            }

            // Yıldızları başlangıçta boş yap
            if (starImages != null)
            {
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] != null)
                    {
                        starImages[i].sprite = starEmptySprite;
                        starImages[i].transform.localScale = Vector3.zero;
                    }
                }
            }

            if (gameObject.activeInHierarchy)
            {
                if (_animateCoroutine != null) StopCoroutine(_animateCoroutine);
                _animateCoroutine = StartCoroutine(AnimateVictoryEntranceCoroutine(result.Stars));
            }
        }

        public void HideVictory()
        {
            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }

            if (UIManager.Instance != null && UIManager.Instance.HasBlockingScreenOpen())
            {
                UIManager.Instance.RefreshGamePauseState();
            }
            else if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeGame();
            }
            else
            {
                Time.timeScale = 1f;
            }
        }

        private IEnumerator AnimateVictoryEntranceCoroutine(int earnedStars)
        {
            if (cardBox != null)
            {
                cardBox.localScale = Vector3.one * 0.4f;
                float duration = 0.35f;
                float elapsed = 0f;

                // Ease Out Back
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float scaleOvershoot = 1.70158f;
                    float scaleT = 1f + (scaleOvershoot + 1f) * Mathf.Pow(t - 1f, 3f) + scaleOvershoot * Mathf.Pow(t - 1f, 2f);

                    cardBox.localScale = Vector3.one * Mathf.Clamp(scaleT, 0.4f, 1.15f);
                    yield return null;
                }
                cardBox.localScale = Vector3.one;
            }

            yield return new WaitForSeconds(0.15f);

            // Yıldızları sırayla patlatarak aç
            if (starImages != null)
            {
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] == null) continue;

                    bool isFilled = (i < earnedStars);
                    starImages[i].sprite = isFilled ? starFilledSprite : starEmptySprite;
                    starImages[i].color = isFilled ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.6f);

                    // Pop in star
                    float starElapsed = 0f;
                    float starDuration = 0.22f;
                    while (starElapsed < starDuration)
                    {
                        starElapsed += Time.unscaledDeltaTime;
                        float st = Mathf.Clamp01(starElapsed / starDuration);
                        float scale = 1f + 0.4f * Mathf.Sin(st * Mathf.PI);
                        starImages[i].transform.localScale = Vector3.one * Mathf.Lerp(0f, scale, st);
                        yield return null;
                    }
                    starImages[i].transform.localScale = Vector3.one;

                    yield return new WaitForSeconds(0.1f);
                }
            }

            _animateCoroutine = null;
        }

        private void OnNextLevelClicked()
        {
            HideVictory();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ProceedToNextLevelImmediate();
            }
        }

        private void OnRetryClicked()
        {
            HideVictory();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
        }

        public void SetReferences(
            GameObject root,
            Image overlay,
            RectTransform box,
            TextMeshProUGUI title,
            TextMeshProUGUI rank,
            Image[] stars,
            Sprite filled,
            Sprite empty,
            TextMeshProUGUI perf,
            TextMeshProUGUI lanes,
            TextMeshProUGUI time,
            TextMeshProUGUI rewards,
            Button nextBtn,
            Button retryBtn)
        {
            popupRoot = root;
            darkOverlay = overlay;
            cardBox = box;
            titleText = title;
            rankTitleText = rank;
            starImages = stars;
            starFilledSprite = filled;
            starEmptySprite = empty;
            performanceText = perf;
            lanesInfoText = lanes;
            timeInfoText = time;
            rewardSummaryText = rewards;
            nextLevelButton = nextBtn;
            retryButton = retryBtn;
        }
    }
}
