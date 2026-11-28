using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game;
using Game.Data;

namespace UI
{
    /// <summary>
    /// Seviye kaybedildiğinde (tüm koridorlar yok edildiğinde veya süre bittiğinde) ekrana gelen,
    /// yenilgi nedenini, öldürülen düşman istatistiğini gösteren ve "Tekrar Dene" butonu sunan yaratıcı popup.
    /// Tüm UI bileşenleri Unity Editöründe oluşturulur ve serialize edilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class DefeatPopupController : MonoBehaviour
    {
        private static DefeatPopupController _instance;
        public static DefeatPopupController Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<DefeatPopupController>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Referansları (Editörden Atanır)")]
        [Tooltip("Popup panelinin kök GameObject'i (açılıp kapatılacak nesne).")]
        [SerializeField] private GameObject popupRoot;
        [Tooltip("Karartma arka planı (Dark Background).")]
        [SerializeField] private Image darkOverlay;
        [Tooltip("Animasyonla büyüyüp küçülecek ana kart RectTransform.")]
        [SerializeField] private RectTransform cardBox;
        [Tooltip("Yenilgi ana başlığı (Örn: SAVUNMA ÇÖKTÜ!).")]
        [SerializeField] private TextMeshProUGUI titleText;
        [Tooltip("Yenilgi sebebi açıklaması.")]
        [SerializeField] private TextMeshProUGUI reasonText;
        [Tooltip("Bölüm istatistikleri metni (Öldürülen düşman, geçen süre vb.).")]
        [SerializeField] private TextMeshProUGUI statsText;
        [Tooltip("Bölümü yeniden başlatan Retry butonu.")]
        [SerializeField] private Button retryButton;
        [Tooltip("Ana menüye dönen buton.")]
        [SerializeField] private Button homeButton;

        private Coroutine _animateCoroutine;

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
            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(OnRetryClicked);
                retryButton.onClick.AddListener(OnRetryClicked);
            }

            if (homeButton != null)
            {
                homeButton.onClick.RemoveListener(OnHomeClicked);
                homeButton.onClick.AddListener(OnHomeClicked);
            }
        }

        private void OnDestroy()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
            if (homeButton != null) homeButton.onClick.RemoveListener(OnHomeClicked);
        }

        /// <summary>
        /// Yenilgi popup'ını neden ve istatistik bilgileriyle birlikte animasyonlu olarak açar.
        /// </summary>
        public void ShowDefeat(DefeatReason reason, int lostLanes, int totalLanes, int killedEnemies, int totalEnemies, float timeElapsed)
        {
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
                if (reason == DefeatReason.TimeOut)
                {
                    titleText.text = "ZAMAN TÜKENDİ!";
                }
                else if (reason == DefeatReason.EnemyTargetNotReached)
                {
                    titleText.text = "GÖREV BAŞARISIZ!";
                }
                else
                {
                    titleText.text = "SAVUNMA ÇÖKTÜ!";
                }
            }

            if (reasonText != null)
            {
                if (reason == DefeatReason.TimeOut)
                {
                    reasonText.text = "Verilen süre bitti ancak hatta hala düşmanlar vardı!";
                }
                else if (reason == DefeatReason.EnemyTargetNotReached)
                {
                    reasonText.text = $"Düşman dalgaları sona erdi ancak hedef düşman sayısına ({killedEnemies}/{totalEnemies}) ulaşılamadı!";
                }
                else
                {
                    reasonText.text = $"Tüm aktif koridorlar ({lostLanes}/{totalLanes}) düşmanlar tarafından yok edildi!";
                }
            }

            if (statsText != null)
            {
                int min = Mathf.FloorToInt(timeElapsed / 60f);
                int sec = Mathf.FloorToInt(timeElapsed % 60f);
                statsText.text = $"Öldürülen Düşman: {killedEnemies} / {totalEnemies}\nSavunulan Süre: {min:00}:{sec:00}";
            }

            if (gameObject.activeInHierarchy)
            {
                if (_animateCoroutine != null) StopCoroutine(_animateCoroutine);
                _animateCoroutine = StartCoroutine(AnimateEntranceCoroutine());
            }
        }

        public void HideDefeat()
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

        private IEnumerator AnimateEntranceCoroutine()
        {
            if (cardBox == null) yield break;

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
            _animateCoroutine = null;
        }

        private void OnRetryClicked()
        {
            HideDefeat();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
        }

        private void OnHomeClicked()
        {
            HideDefeat();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenScreen(ScreenType.MainMenu);
            }
        }

        public void SetReferences(GameObject root, Image overlay, RectTransform box, TextMeshProUGUI title, TextMeshProUGUI reason, TextMeshProUGUI stats, Button retry, Button home)
        {
            popupRoot = root;
            darkOverlay = overlay;
            cardBox = box;
            titleText = title;
            reasonText = reason;
            statsText = stats;
            retryButton = retry;
            homeButton = home;
        }
    }
}
