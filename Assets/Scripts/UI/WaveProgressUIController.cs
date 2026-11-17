using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace UI
{
    /// <summary>
    /// TopBar üzerinde mevcut seviye numarasını, toplam düşman hedefini ve öldürülen düşman sayısını
    /// görsel bir ilerleme çubuğuyla (Progress Bar) gösteren kontrolcü.
    /// Tüm UI referansları Unity Editöründe serialize edilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class WaveProgressUIController : MonoBehaviour
    {
        public static WaveProgressUIController Instance { get; private set; }

        [Header("UI Referansları (Editörden Atanır)")]
        [Tooltip("Seviye başlığı (Örn: BÖLÜM 1 veya BOSS DALGASI).")]
        [SerializeField] private TextMeshProUGUI waveTitleText;
        [Tooltip("Düşman sayacı (Örn: DÜŞMAN: 2 / 4).")]
        [SerializeField] private TextMeshProUGUI enemyCountText;
        [Tooltip("İlerleme çubuğu ön plan dolgusu.")]
        [SerializeField] private Image progressBarFill;
        [Tooltip("Düşman / Kafatası ikonu.")]
        [SerializeField] private Image skullIcon;
        [Tooltip("İlerleme panelinin ana transformu.")]
        [SerializeField] private RectTransform punchTarget;

        [Header("Görsel Ayarlar")]
        [SerializeField] private Color normalBarColor = new Color(0.2f, 0.8f, 0.3f, 1f);
        [SerializeField] private Color bossBarColor = new Color(0.9f, 0.2f, 0.2f, 1f);

        private int _totalEnemies = 10;
        private int _killedEnemies = 0;
        private Coroutine _punchCoroutine;
        private Vector3 _iconOriginalScale = Vector3.one;

        public TextMeshProUGUI WaveTitleText
        {
            get => waveTitleText;
            set => waveTitleText = value;
        }

        public TextMeshProUGUI EnemyCountText
        {
            get => enemyCountText;
            set => enemyCountText = value;
        }

        public Image ProgressBarFill
        {
            get => progressBarFill;
            set => progressBarFill = value;
        }

        public Image SkullIcon
        {
            get => skullIcon;
            set => skullIcon = value;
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

            if (skullIcon != null)
            {
                _iconOriginalScale = skullIcon.rectTransform.localScale;
            }
        }

        /// <summary>
        /// Seviye başladığında düşman hedefini ve başlığı ayarlar.
        /// </summary>
        public void InitializeWave(int levelNumber, int totalEnemies, bool isBossWave)
        {
            _totalEnemies = Mathf.Max(1, totalEnemies);
            _killedEnemies = 0;

            if (waveTitleText != null)
            {
                waveTitleText.text = isBossWave ? "BOSS DALGASI!" : $"SEVİYE {levelNumber}";
                waveTitleText.color = isBossWave ? new Color(1f, 0.3f, 0.3f, 1f) : Color.white;
            }

            if (progressBarFill != null)
            {
                progressBarFill.color = isBossWave ? bossBarColor : normalBarColor;
                progressBarFill.fillAmount = 0f;
            }

            UpdateDisplay();
        }

        /// <summary>
        /// Dalga ilerledikçe başlık metnini ve dalga numarasını günceller.
        /// </summary>
        public void SetWaveInfo(int currentWave, int totalWaves, int levelNumber, bool isFinalWave)
        {
            if (waveTitleText != null)
            {
                if (levelNumber % 5 == 0 && isFinalWave)
                {
                    waveTitleText.text = "BOSS DALGASI!";
                    waveTitleText.color = new Color(1f, 0.25f, 0.25f, 1f);
                }
                else if (isFinalWave)
                {
                    waveTitleText.text = $"SON DALGA ({currentWave}/{totalWaves})";
                    waveTitleText.color = new Color(1f, 0.75f, 0.2f, 1f);
                }
                else
                {
                    waveTitleText.text = $"SEVİYE {levelNumber} - DALGA {currentWave}/{totalWaves}";
                    waveTitleText.color = Color.white;
                }
            }
        }

        /// <summary>
        /// Düşman öldürüldüğünde ilerlemeyi günceller ve minik punch animasyonu yapar.
        /// </summary>
        public void UpdateEnemyKilled(int killedCount, int totalEnemies)
        {
            _killedEnemies = Mathf.Clamp(killedCount, 0, totalEnemies);
            _totalEnemies = Mathf.Max(1, totalEnemies);

            UpdateDisplay();

            if (gameObject.activeInHierarchy && skullIcon != null)
            {
                if (_punchCoroutine != null) StopCoroutine(_punchCoroutine);
                _punchCoroutine = StartCoroutine(PunchSkullCoroutine());
            }
        }

        private void UpdateDisplay()
        {
            if (enemyCountText != null)
            {
                int remaining = Mathf.Max(0, _totalEnemies - _killedEnemies);
                enemyCountText.text = $"DÜŞMAN: {_killedEnemies} / {_totalEnemies}";
            }

            if (progressBarFill != null && _totalEnemies > 0)
            {
                float targetFill = Mathf.Clamp01((float)_killedEnemies / _totalEnemies);
                progressBarFill.fillAmount = targetFill;
            }
        }

        private IEnumerator PunchSkullCoroutine()
        {
            if (skullIcon == null) yield break;

            RectTransform rt = skullIcon.rectTransform;
            float duration = 0.2f;
            float elapsed = 0f;
            Vector3 peakScale = _iconOriginalScale * 1.35f;

            while (elapsed < duration * 0.5f)
            {
                elapsed += Time.deltaTime;
                rt.localScale = Vector3.Lerp(_iconOriginalScale, peakScale, elapsed / (duration * 0.5f));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < duration * 0.5f)
            {
                elapsed += Time.deltaTime;
                rt.localScale = Vector3.Lerp(peakScale, _iconOriginalScale, elapsed / (duration * 0.5f));
                yield return null;
            }

            rt.localScale = _iconOriginalScale;
            _punchCoroutine = null;
        }

        public void SetReferences(TextMeshProUGUI title, TextMeshProUGUI count, Image fill, Image icon, RectTransform target)
        {
            waveTitleText = title;
            enemyCountText = count;
            progressBarFill = fill;
            skullIcon = icon;
            punchTarget = target;
            if (skullIcon != null)
            {
                _iconOriginalScale = skullIcon.rectTransform.localScale;
            }
        }
    }
}
