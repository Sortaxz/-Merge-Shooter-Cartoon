using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI;

namespace Game
{
    /// <summary>
    /// Düşman öldüğünde yere saçılan ve ardından ekrandaki para/elmas barına kavisli bir yayla
    /// uçan ödül parçacıklarını (Gold & Gem) ve +Gold yüzen yazılarını yöneten görsel efekt yöneticisi.
    /// Tüm UI nesneleri (Konteyner ve Prefab'ler) Unity Editöründe oluşturulur ve serialize edilir.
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

        [Header("Animasyon Parametreleri")]
        [Tooltip("Düşman öldüğünde paraların dışarı saçılma yarıçapı.")]
        [SerializeField] private float burstRadius = 75f;
        [Tooltip("Dışarı patlama / saçılma süresi (Saniye).")]
        [SerializeField] private float burstDuration = 0.3f;
        [Tooltip("Hedefe doğru kavisli uçuş süresi (Saniye).")]
        [SerializeField] private float flyDuration = 0.55f;
        [Tooltip("Paraların hedefe tek tek sıralı gitmesi için aradaki gecikme (Saniye).")]
        [SerializeField] private float staggerDelay = 0.06f;

        [Header("Yüzen Yazı (Floating Text)")]
        [SerializeField] private bool showFloatingText = true;
        [SerializeField] private Color goldTextColor = new Color(1f, 0.9f, 0.2f, 1f);
        [SerializeField] private Color gemTextColor = new Color(0.2f, 0.9f, 1f, 1f);

        private Canvas _targetCanvas;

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
            set => vfxContainer = value;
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
        /// Düşman öldüğünde çağrılır: Altın ve şansına bağlı Elmas ödülünü efektli olarak fırlatır.
        /// </summary>
        public void SpawnLootFromEnemy(Enemy enemy)
        {
            if (enemy == null || enemy.Data == null) return;

            Vector3 worldPos = enemy.transform.position;
            int gold = enemy.Data.GoldReward;
            float gemChance = enemy.Data.GemDropChance;
            int gemReward = enemy.Data.GemReward;

            SpawnLoot(worldPos, gold, gemChance, gemReward);
        }

        /// <summary>
        /// Belirtilen dünya/ekran pozisyonunda ödül fırlatır.
        /// </summary>
        public void SpawnLoot(Vector3 worldPosition, int totalGold, float gemChance = 0f, int gemAmount = 1)
        {
            if (vfxContainer == null)
            {
                EnsureCanvasAndContainer();
                if (vfxContainer == null) return;
            }

            EnsureTargets();

            Vector2 spawnCanvasPos = WorldOrScreenToCanvasPos(worldPosition);

            // 1. Yüzen Yazı (+Gold, +Gem)
            if (showFloatingText && totalGold > 0)
            {
                SpawnFloatingText(spawnCanvasPos, $"+{totalGold}", goldTextColor);
            }

            // 2. Altın Sikkesi Parçacıkları (Görsel doyum için 3-6 parça halinde yayılır)
            int tokenCount = Mathf.Clamp(Mathf.CeilToInt(totalGold / 3f), 3, 7);
            int goldPerToken = Mathf.Max(1, totalGold / tokenCount);
            int remainderGold = totalGold - (goldPerToken * tokenCount);

            for (int i = 0; i < tokenCount; i++)
            {
                int currentTokenGold = goldPerToken + (i == 0 ? remainderGold : 0);
                float delay = i * staggerDelay;
                StartCoroutine(AnimateLootToken(spawnCanvasPos, goldTarget, coinTokenPrefab, currentTokenGold, delay, isGem: false));
            }

            // 3. Şans Faktörü: Düşük İhtimalle Elmas (Gem) Düşüşü
            if (gemChance > 0f)
            {
                float roll = Random.Range(0f, 100f);
                if (roll <= gemChance)
                {
                    int gems = Mathf.Max(1, gemAmount);
                    if (showFloatingText)
                    {
                        SpawnFloatingText(spawnCanvasPos + new Vector2(0f, 35f), $"+{gems} GEM!", gemTextColor);
                    }

                    RectTransform target = gemTarget != null ? gemTarget : goldTarget;
                    StartCoroutine(AnimateLootToken(spawnCanvasPos, target, gemTokenPrefab != null ? gemTokenPrefab : coinTokenPrefab, gems, 0.15f, isGem: true));
                }
            }
        }

        private Vector2 WorldOrScreenToCanvasPos(Vector3 worldPos)
        {
            if (_targetCanvas == null || vfxContainer == null) return Vector2.zero;

            Camera cam = _targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _targetCanvas.worldCamera;
            if (cam == null) cam = Camera.main;

            Vector2 screenPos = cam != null ? (Vector2)cam.WorldToScreenPoint(worldPos) : (Vector2)worldPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(vfxContainer, screenPos, cam, out Vector2 localPoint);
            return localPoint;
        }

        private IEnumerator AnimateLootToken(Vector2 startPos, RectTransform target, GameObject tokenPrefab, int rewardAmount, float delay, bool isGem)
        {
            if (vfxContainer == null || tokenPrefab == null) yield break;

            GameObject tokenObj = Instantiate(tokenPrefab, vfxContainer);
            tokenObj.SetActive(true);

            RectTransform rt = tokenObj.GetComponent<RectTransform>();
            rt.anchoredPosition = startPos;
            rt.localScale = Vector3.zero;

            // Rastgele saçılma yönü (Yukarı yönlü hafif yay biçiminde)
            float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
            float dist = Random.Range(burstRadius * 0.6f, burstRadius * 1.2f);
            Vector2 burstTarget = startPos + new Vector2(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist);

            // AŞAMA 1: Dışarı Saçılma & Büyüme (Burst / Pop Out)
            float elapsed = 0f;
            while (elapsed < burstDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / burstDuration);
                
                // Ease-Out Back (Yaylanarak büyüme)
                float scaleOvershoot = 1.70158f;
                float scaleT = 1f + (scaleOvershoot + 1f) * Mathf.Pow(t - 1f, 3f) + scaleOvershoot * Mathf.Pow(t - 1f, 2f);
                rt.localScale = Vector3.one * Mathf.Clamp(scaleT, 0f, 1.3f);

                // Quad Out pozisyon
                float posT = 1f - (1f - t) * (1f - t);
                rt.anchoredPosition = Vector2.Lerp(startPos, burstTarget, posT);

                yield return null;
            }

            rt.localScale = Vector3.one;
            rt.anchoredPosition = burstTarget;

            // AŞAMA 2: Kısa Havada Kalış (Stagger Delay)
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }

            // AŞAMA 3: Kavisli Bezier Uçuşu (Flight to Top UI)
            Vector2 currentBurstPos = rt.anchoredPosition;
            elapsed = 0f;

            Vector2 targetPos = GetTargetCanvasPosition(target);
            Vector2 midPoint = (currentBurstPos + targetPos) * 0.5f;
            float curveOffset = (currentBurstPos.x < targetPos.x ? -100f : 100f);
            Vector2 controlPoint = midPoint + new Vector2(curveOffset, 120f);

            while (elapsed < flyDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / flyDuration);

                // Ease In Quad (Hızlanarak hedefe çekilme)
                float easeT = t * t;

                targetPos = GetTargetCanvasPosition(target);

                Vector2 bezierPos = Mathf.Pow(1f - easeT, 2f) * currentBurstPos + 
                                    2f * (1f - easeT) * easeT * controlPoint + 
                                    Mathf.Pow(easeT, 2f) * targetPos;

                rt.anchoredPosition = bezierPos;

                float currentScale = Mathf.Lerp(1.2f, 0.75f, easeT);
                rt.localScale = Vector3.one * currentScale;

                yield return null;
            }

            // AŞAMA 4: Hedefe Çarpma & Ödülü Kasaya Ekleme
            if (isGem)
            {
                if (CurrencyManager.Instance != null)
                {
                    CurrencyManager.Instance.AddGems(rewardAmount);
                }
            }
            else
            {
                if (CurrencyManager.Instance != null)
                {
                    CurrencyManager.Instance.AddGold(rewardAmount);
                }

                if (CurrencyUIController.Instance != null)
                {
                    CurrencyUIController.Instance.TriggerPunch();
                }
            }

            Destroy(tokenObj);
        }

        private Vector2 GetTargetCanvasPosition(RectTransform target)
        {
            if (target == null || vfxContainer == null || _targetCanvas == null) return new Vector2(0f, 400f);

            Camera cam = _targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _targetCanvas.worldCamera;
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, target.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(vfxContainer, screenPoint, cam, out Vector2 localPoint);
            return localPoint;
        }

        private void SpawnFloatingText(Vector2 canvasPos, string text, Color color)
        {
            if (vfxContainer == null || floatingTextPrefab == null) return;

            GameObject textObj = Instantiate(floatingTextPrefab, vfxContainer);
            textObj.SetActive(true);

            RectTransform rt = textObj.GetComponent<RectTransform>();
            rt.anchoredPosition = canvasPos + new Vector2(0f, 30f);

            TextMeshProUGUI tmp = textObj.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null)
            {
                tmp.text = text;
                tmp.color = color;
            }

            StartCoroutine(AnimateFloatingText(textObj, rt, tmp));
        }

        private IEnumerator AnimateFloatingText(GameObject obj, RectTransform rt, TextMeshProUGUI tmp)
        {
            float duration = 0.85f;
            float elapsed = 0f;
            Vector2 startPos = rt.anchoredPosition;
            Vector2 endPos = startPos + new Vector2(0f, 65f);
            Color initialColor = tmp != null ? tmp.color : Color.white;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, 1f - Mathf.Pow(1f - t, 2f));

                if (t > 0.6f && tmp != null)
                {
                    float fadeT = (t - 0.6f) / 0.4f;
                    tmp.color = new Color(initialColor.r, initialColor.g, initialColor.b, 1f - fadeT);
                }

                yield return null;
            }

            Destroy(obj);
        }
    }
}
