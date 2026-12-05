using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI;

namespace Game
{
    /// <summary>
    /// Düşman öldüğünde, dalga temizlendiğinde veya bölüm kazanıldığında ekranın üst alanındaki
    /// para barı (CoinBG) çevresinde tıklamaları kesinlikle engellemeden (raycastTarget = false)
    /// +Altın / +Elmas bildirim animasyonunu oynatan görsel efekt yöneticisi.
    /// Altın/Elmas değerleri artık gecikmesiz olarak doğrudan CurrencyManager'a işlenir.
    /// </summary>
    [DisallowMultipleComponent]
    public class RewardVFXManager : MonoBehaviour
    {
        public static RewardVFXManager Instance { get; private set; }

        [Header("Hedef UI Referansları (Editörden Atanır)")]
        [Tooltip("Paraların uçacağı UI hedefi (TopBar altındaki CoinBG).")]
        [SerializeField] private RectTransform goldTarget;
        [Tooltip("Elmasların uçacağı UI hedefi (Varsa).")]
        [SerializeField] private RectTransform gemTarget;
        [Tooltip("Efektlerin içinde renderlanacağı Canvas konteyneri.")]
        [SerializeField] private RectTransform vfxContainer;

        [Header("UI Prefab Referansları (Editörden Atanır)")]
        [Tooltip("Altın sikkesi UI prefabı.")]
        [SerializeField] private GameObject coinTokenPrefab;
        [Tooltip("Elmas UI prefabı.")]
        [SerializeField] private GameObject gemTokenPrefab;
        [Tooltip("Yüzen metin (+Gold, +Gem) UI prefabı.")]
        [SerializeField] private GameObject floatingTextPrefab;

        [Header("Üst Bar Ödül Animasyonu Ayarları")]
        [Tooltip("Ödül metninin CoinBG altında başlayacağı dikey ofset (piksel).")]
        [SerializeField] private float startYOffset = -38f;
        [Tooltip("Ödül metninin CoinBG'ye doğru yükseleceği bitiş dikey ofseti (piksel).")]
        [SerializeField] private float endYOffset = -8f;
        [Tooltip("Ödül metninin sağa kayma ofseti (sol taraftaki coin ikonuna çarpmaması için).")]
        [SerializeField] private float horizontalBaseOffset = 28f;
        [Tooltip("Yatay dağılma payı (ardışık öldürmelerde üst üste binmeyi azaltır).")]
        [SerializeField] private float horizontalJitter = 22f;
        [Tooltip("Animasyon toplam süresi (Saniye).")]
        [SerializeField] private float popupDuration = 0.55f;
        [Tooltip("Aynı anda ekranda gösterilecek maksimum üst bar ödül yazısı sayısı.")]
        [SerializeField] private int maxConcurrentPopups = 8;

        [Header("Yüzen Yazı (Floating Text)")]
        [SerializeField] private bool showFloatingText = true;
        [SerializeField] private Color goldTextColor = new Color(1f, 0.9f, 0.2f, 1f);
        [SerializeField] private Color gemTextColor = new Color(0.2f, 0.9f, 1f, 1f);

        private Canvas _targetCanvas;
        private int _activePopupCount = 0;

        public RectTransform GoldTarget
        {
            get => goldTarget;
            set => goldTarget = value;
        }

        public RectTransform GemTarget
        {
            get => gemTarget;
            set => gemTarget = value;
        }

        public RectTransform VfxContainer
        {
            get => vfxContainer;
            set
            {
                vfxContainer = value;
                EnsureNonBlockingContainer();
            }
        }

        public GameObject CoinTokenPrefab
        {
            get => coinTokenPrefab;
            set => coinTokenPrefab = value;
        }

        public GameObject GemTokenPrefab
        {
            get => gemTokenPrefab;
            set => gemTokenPrefab = value;
        }

        public GameObject FloatingTextPrefab
        {
            get => floatingTextPrefab;
            set => floatingTextPrefab = value;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureCanvasAndContainer();
            EnsureTargets();
            LoadFallbackPrefabsIfNeeded();
        }

        private void EnsureCanvasAndContainer()
        {
            if (_targetCanvas == null)
            {
                _targetCanvas = FindAnyObjectByType<Canvas>();
            }

            if (vfxContainer == null && _targetCanvas != null)
            {
                Transform existing = _targetCanvas.transform.Find("RewardVFXContainer");
                if (existing != null)
                {
                    vfxContainer = existing.GetComponent<RectTransform>();
                }
            }

            EnsureNonBlockingContainer();
        }

        private void EnsureNonBlockingContainer()
        {
            if (vfxContainer == null) return;

            CanvasGroup cg = vfxContainer.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = vfxContainer.gameObject.AddComponent<CanvasGroup>();
            }
            cg.blocksRaycasts = false;
            cg.interactable = false;
        }

        private void EnsureTargets()
        {
            if (goldTarget == null)
            {
                if (CurrencyUIController.Instance != null && CurrencyUIController.Instance.PunchTarget != null)
                {
                    goldTarget = CurrencyUIController.Instance.PunchTarget;
                }
                else
                {
                    GameObject coinBg = GameObject.Find("CoinBG");
                    if (coinBg != null)
                    {
                        goldTarget = coinBg.GetComponent<RectTransform>();
                    }
                }
            }
        }

        private void LoadFallbackPrefabsIfNeeded()
        {
            if (coinTokenPrefab == null)
            {
                coinTokenPrefab = Resources.Load<GameObject>("Prefabs/UI/CoinToken_Prefab");
            }

            if (gemTokenPrefab == null)
            {
                gemTokenPrefab = Resources.Load<GameObject>("Prefabs/UI/GemToken_Prefab");
            }

            if (floatingTextPrefab == null)
            {
                floatingTextPrefab = Resources.Load<GameObject>("Prefabs/UI/FloatingText_Prefab");
            }
        }

        /// <summary>
        /// Geriye dönük uyumluluk: Düşman öldüğünde görsel ödül efektini oynatır (altın kasaya anında işlenir).
        /// </summary>
        public void SpawnLootFromEnemy(Enemy enemy)
        {
            if (enemy == null || enemy.Data == null) return;
            ShowTopBarRewardPopup(enemy.Data.GoldReward, 0);
        }

        /// <summary>
        /// Geriye dönük uyumluluk: Sadece görsel üst bar ödül bildirimini tetikler (ekstra altın eklemez).
        /// </summary>
        public void SpawnLoot(Vector3 worldPosition, int totalGold, float gemChance = 0f, int gemAmount = 1)
        {
            int gems = (gemChance > 0f && gemAmount > 0) ? gemAmount : 0;
            ShowTopBarRewardPopup(totalGold, gems);
        }

        /// <summary>
        /// Ekranın üst alanındaki CoinBG hedefi çevresinde tıklamayı engellemeyen +Altın / +Elmas animasyonu oynatır.
        /// </summary>
        public void ShowTopBarRewardPopup(int totalGold, int gemAmount = 0)
        {
            if (!showFloatingText || (totalGold <= 0 && gemAmount <= 0))
                return;

            if (vfxContainer == null)
            {
                EnsureCanvasAndContainer();
                if (vfxContainer == null) return;
            }

            EnsureTargets();

            if (!gameObject.activeInHierarchy || !vfxContainer.gameObject.activeInHierarchy)
                return;

            if (totalGold > 0 && _activePopupCount < maxConcurrentPopups)
            {
                Vector2 targetPos = GetTargetCanvasPosition(goldTarget);
                float xJitter = horizontalBaseOffset + Random.Range(-horizontalJitter, horizontalJitter);
                SpawnTopBarFloatingText(targetPos, xJitter, $"+{totalGold}", goldTextColor, triggerPunch: true);
            }

            if (gemAmount > 0 && _activePopupCount < maxConcurrentPopups)
            {
                RectTransform target = gemTarget != null ? gemTarget : goldTarget;
                Vector2 targetPos = GetTargetCanvasPosition(target);
                SpawnTopBarFloatingText(targetPos + new Vector2(0f, -26f), Random.Range(-15f, 15f), $"+{gemAmount} GEM", gemTextColor, triggerPunch: false);
            }
        }

        private void SpawnTopBarFloatingText(Vector2 targetCanvasPos, float xOffset, string text, Color color, bool triggerPunch)
        {
            if (vfxContainer == null) return;

            GameObject textObj;
            if (floatingTextPrefab != null)
            {
                textObj = Instantiate(floatingTextPrefab, vfxContainer);
            }
            else
            {
                textObj = new GameObject("TopRewardText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                textObj.transform.SetParent(vfxContainer, false);
                RectTransform fallbackRt = textObj.GetComponent<RectTransform>();
                fallbackRt.sizeDelta = new Vector2(180f, 44f);
            }

            textObj.SetActive(true);
            textObj.transform.SetAsLastSibling();

            // Tıklama ve oyun akışının kesinlikle engellenmemesi için tüm raycastleri kapat
            Graphic[] graphics = textObj.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                graphics[i].raycastTarget = false;
            }

            CanvasGroup cg = textObj.GetComponent<CanvasGroup>();
            if (cg == null)
            {
                cg = textObj.AddComponent<CanvasGroup>();
            }
            cg.blocksRaycasts = false;
            cg.interactable = false;

            RectTransform rt = textObj.GetComponent<RectTransform>();
            Vector2 startPos = targetCanvasPos + new Vector2(xOffset, startYOffset);
            Vector2 endPos = targetCanvasPos + new Vector2(xOffset * 0.2f, endYOffset);
            rt.anchoredPosition = startPos;
            rt.localScale = Vector3.one * 0.7f;

            TextMeshProUGUI tmp = textObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = text;
                tmp.color = color;
                tmp.raycastTarget = false;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
            }

            _activePopupCount++;
            StartCoroutine(AnimateTopBarPopup(textObj, rt, cg, startPos, endPos, triggerPunch));
        }

        private IEnumerator AnimateTopBarPopup(GameObject obj, RectTransform rt, CanvasGroup cg, Vector2 startPos, Vector2 endPos, bool triggerPunch)
        {
            float duration = Mathf.Max(0.2f, popupDuration);
            float elapsed = 0f;
            bool punchTriggered = false;

            while (elapsed < duration)
            {
                if (obj == null) yield break;

                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, easeOut);

                // İlk %25 sürede hızlıca 1.15x büyüyüp sonra normal boyuta yerleşir
                float scale = t < 0.25f
                    ? Mathf.Lerp(0.7f, 1.15f, t / 0.25f)
                    : Mathf.Lerp(1.15f, 0.95f, (t - 0.25f) / 0.75f);
                rt.localScale = Vector3.one * scale;

                // Son %35 sürede akıcı fade-out ve CoinBG punch
                if (t >= 0.65f)
                {
                    if (triggerPunch && !punchTriggered)
                    {
                        punchTriggered = true;
                        CurrencyUIController.Instance?.TriggerPunch();
                    }
                    cg.alpha = Mathf.Clamp01(1f - ((t - 0.65f) / 0.35f));
                }
                else
                {
                    cg.alpha = 1f;
                }

                yield return null;
            }

            if (triggerPunch && !punchTriggered)
            {
                CurrencyUIController.Instance?.TriggerPunch();
            }

            _activePopupCount = Mathf.Max(0, _activePopupCount - 1);
            if (obj != null)
            {
                Destroy(obj);
            }
        }

        private Vector2 GetTargetCanvasPosition(RectTransform target)
        {
            if (target == null || vfxContainer == null)
                return new Vector2(0f, 400f);

            if (_targetCanvas == null)
            {
                _targetCanvas = vfxContainer.GetComponentInParent<Canvas>();
            }

            Camera cam = (_targetCanvas != null && _targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? _targetCanvas.worldCamera
                : null;

            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, target.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(vfxContainer, screenPoint, cam, out Vector2 localPoint);
            return localPoint;
        }
    }
}
