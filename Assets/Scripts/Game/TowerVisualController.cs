using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Kulenin görsel öğelerini (Can Barı UI ve Hasar Parlaması Efekti) yöneten bileşen.
    /// Can barını dinamik oluşturur veya mevcut nesneyi bağlar, hasar aldığında can barını günceller ve sprite flaşlatır.
    /// </summary>
    [DisallowMultipleComponent]
    public class TowerVisualController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Tower tower;
        [SerializeField] private Image towerImage;

        [Header("Can Barı (Health Bar)")]
        [SerializeField] private bool autoCreateHealthBar = true;
        [SerializeField] private Vector2 healthBarOffset = new Vector2(0f, 85f);
        [SerializeField] private Vector2 healthBarSize = new Vector2(120f, 22f);
        [SerializeField] private Image hpBarBackground;
        [SerializeField] private Image hpBarForeground;
        [SerializeField] private TMPro.TextMeshProUGUI hpText;

        [Header("Hasar Flaş Efekti (Damage Flash)")]
        [SerializeField] private Color damageFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private float flashDuration = 0.08f;

        [Header("Seçim Göstergesi (Selection Indicator)")]
        [SerializeField] private GameObject selectionOutline;
        [SerializeField] private Material selectionShaderMaterial;
        [SerializeField] private Vector2 selectionOffsetMin = new Vector2(-6f, -6f);
        [SerializeField] private Vector2 selectionOffsetMax = new Vector2(6f, 6f);
        [SerializeField] private Color selectionColor = new Color(0.22f, 0.95f, 0.75f, 1f);

        private Coroutine _flashCoroutine;
        private Coroutine _selectionFadeCoroutine;
        private Coroutine _upgradePunchCoroutine;
        private CanvasGroup _selectionCanvasGroup;
        private Image _selectionImage;
        private Material _selectionMaterialInstance;
        private Color _originalColor = Color.white;
        private GameObject _healthBarRoot;
        private TMPro.TextMeshProUGUI _upgradeLevelBadgeText;

        #region Properties
        public Tower Tower => tower;
        public GameObject HealthBarRoot => _healthBarRoot;
        public Image HpBarForeground => hpBarForeground;
        public TMPro.TextMeshProUGUI HpText => hpText;
        public GameObject SelectionOutline => selectionOutline;
        #endregion

        private void Awake()
        {
            if (tower == null)
            {
                tower = GetComponent<Tower>();
            }
            if (towerImage == null)
            {
                towerImage = GetComponent<Image>();
            }

            if (towerImage != null)
            {
                _originalColor = towerImage.color;
            }

            SetupHealthBar();
        }

        private void OnEnable()
        {
            RegisterEvents();
            if (tower != null && tower.Data != null)
            {
                UpdateHealthBar(tower.Data.CurrentHealth, tower.Data.MaxHealth);
            }
        }

        private void OnDisable()
        {
            UnregisterEvents();
            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
                _flashCoroutine = null;
            }
            if (_selectionFadeCoroutine != null)
            {
                StopCoroutine(_selectionFadeCoroutine);
                _selectionFadeCoroutine = null;
            }
            if (_upgradePunchCoroutine != null)
            {
                StopCoroutine(_upgradePunchCoroutine);
                _upgradePunchCoroutine = null;
                transform.localScale = Vector3.one;
            }
            if (towerImage != null)
            {
                towerImage.color = _originalColor;
            }
        }

        public void Initialize(Tower parentTower)
        {
            tower = parentTower;
            if (towerImage == null)
            {
                towerImage = GetComponent<Image>();
            }

            if (towerImage != null)
            {
                _originalColor = towerImage.color;
            }

            SetupHealthBar();

            float currentHp = tower != null && tower.Data != null ? tower.Data.CurrentHealth : 100f;
            float maxHp = tower != null && tower.Data != null ? tower.Data.MaxHealth : 100f;
            UpdateHealthBar(currentHp, maxHp);
            UpdateUpgradeBadge(tower != null ? tower.UpgradeLevel : 1);
        }

        private void RegisterEvents()
        {
            if (tower != null && tower.HealthController != null)
            {
                tower.HealthController.OnHealthChanged += HandleHealthChanged;
                tower.HealthController.OnDamageTaken += HandleDamageTaken;
            }
        }

        private void UnregisterEvents()
        {
            if (tower != null && tower.HealthController != null)
            {
                tower.HealthController.OnHealthChanged -= HandleHealthChanged;
                tower.HealthController.OnDamageTaken -= HandleDamageTaken;
            }
        }

        private void SetupHealthBar()
        {
            if (!autoCreateHealthBar && hpBarForeground != null)
                return;

            Transform existingBar = transform.Find("HealthBar");
            if (existingBar != null)
            {
                _healthBarRoot = existingBar.gameObject;
                RectTransform existingRect = _healthBarRoot.GetComponent<RectTransform>();
                if (existingRect != null)
                {
                    existingRect.anchoredPosition = healthBarOffset;
                    existingRect.sizeDelta = healthBarSize;
                }
                if (hpBarBackground == null) hpBarBackground = existingBar.Find("BG")?.GetComponent<Image>();
                if (hpBarForeground == null) hpBarForeground = existingBar.Find("FG")?.GetComponent<Image>();
                if (hpText == null) hpText = existingBar.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            }

            Sprite bgSprite = Resources.Load<Sprite>("Picture/User interfaces/enemy hp bar/enemy hp bar bg");
            Sprite fgSprite = Resources.Load<Sprite>("Picture/User interfaces/enemy hp bar/enemy hp bar fg");

            if (_healthBarRoot == null)
            {
                _healthBarRoot = new GameObject("HealthBar", typeof(RectTransform));
                _healthBarRoot.transform.SetParent(transform, false);
                RectTransform rootRect = _healthBarRoot.GetComponent<RectTransform>();
                rootRect.anchoredPosition = healthBarOffset;
                rootRect.sizeDelta = healthBarSize;

                // Arkaplan (BG)
                GameObject bgObj = new GameObject("BG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bgObj.transform.SetParent(_healthBarRoot.transform, false);
                RectTransform bgRect = bgObj.GetComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.sizeDelta = Vector2.zero;
                hpBarBackground = bgObj.GetComponent<Image>();

                // Ön Plan (FG - Can Barı)
                GameObject fgObj = new GameObject("FG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                fgObj.transform.SetParent(_healthBarRoot.transform, false);
                RectTransform fgRect = fgObj.GetComponent<RectTransform>();
                fgRect.anchorMin = Vector2.zero;
                fgRect.anchorMax = Vector2.one;
                fgRect.sizeDelta = Vector2.zero;
                hpBarForeground = fgObj.GetComponent<Image>();
            }

            if (_healthBarRoot != null)
            {
                _healthBarRoot.transform.SetAsLastSibling();
                _healthBarRoot.SetActive(true);
            }

            if (hpBarBackground != null && bgSprite != null)
            {
                hpBarBackground.sprite = bgSprite;
            }

            if (hpBarForeground != null)
            {
                if (fgSprite != null) hpBarForeground.sprite = fgSprite;
                hpBarForeground.type = Image.Type.Filled;
                hpBarForeground.fillMethod = Image.FillMethod.Horizontal;
                hpBarForeground.fillOrigin = 0;
            }

            // Sayısal Can Göstergesi (Health Text)
            if (hpText == null && _healthBarRoot != null)
            {
                Transform textTransform = _healthBarRoot.transform.Find("HPText");
                if (textTransform != null)
                {
                    hpText = textTransform.GetComponent<TMPro.TextMeshProUGUI>();
                }
                else
                {
                    GameObject textObj = new GameObject("HPText", typeof(RectTransform), typeof(CanvasRenderer));
                    textObj.transform.SetParent(_healthBarRoot.transform, false);
                    RectTransform textRect = textObj.GetComponent<RectTransform>();
                    textRect.anchorMin = Vector2.zero;
                    textRect.anchorMax = Vector2.one;
                    textRect.sizeDelta = Vector2.zero;
                    hpText = textObj.AddComponent<TMPro.TextMeshProUGUI>();
                    hpText.alignment = TMPro.TextAlignmentOptions.Center;
                    hpText.fontSize = 16f;
                    hpText.color = Color.white;
                    hpText.fontStyle = TMPro.FontStyles.Bold;
                    hpText.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                }
            }

            EnsureUpgradeLevelBadge();
        }

        private void EnsureUpgradeLevelBadge()
        {
            if (_healthBarRoot == null || _upgradeLevelBadgeText != null) return;

            Transform existing = transform.Find("UpgradeLevelBadge");
            if (existing != null)
            {
                _upgradeLevelBadgeText = existing.GetComponent<TMPro.TextMeshProUGUI>();
                return;
            }

            GameObject badgeObj = new GameObject("UpgradeLevelBadge", typeof(RectTransform), typeof(CanvasRenderer));
            badgeObj.transform.SetParent(transform, false);

            RectTransform rt = badgeObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = healthBarOffset + new Vector2(0f, 18f);
            rt.sizeDelta = new Vector2(110f, 20f);

            TMPro.TextMeshProUGUI tmp = badgeObj.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.fontSize = 14f;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.color = new Color(1f, 0.88f, 0.3f, 1f);
            tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;

            _upgradeLevelBadgeText = tmp;
            UpdateUpgradeBadge(tower != null ? tower.UpgradeLevel : 1);
        }

        public void UpdateUpgradeBadge(int upgradeLevel)
        {
            if (_upgradeLevelBadgeText == null) return;

            bool isMax = tower != null && tower.IsMaxUpgradeLevel;
            if (upgradeLevel <= 1 && !isMax)
            {
                _upgradeLevelBadgeText.text = string.Empty;
                return;
            }

            _upgradeLevelBadgeText.text = isMax ? $"MAX (Lv.{upgradeLevel})" : $"Lv.{upgradeLevel}";
            _upgradeLevelBadgeText.color = isMax ? new Color(1f, 0.85f, 0.2f, 1f) : new Color(0.45f, 0.95f, 1f, 1f);
        }

        private void HandleHealthChanged(float current, float max)
        {
            UpdateHealthBar(current, max);
        }

        private void HandleDamageTaken(float damage, float remainingHealth)
        {
            if (tower != null && tower.Data != null)
            {
                UpdateHealthBar(remainingHealth, tower.Data.MaxHealth);
            }
            PlayDamageFlash();
        }

        public void UpdateHealthBar(float current, float max)
        {
            if (max <= 0f) max = 100f;

            if (hpBarForeground != null)
            {
                hpBarForeground.fillAmount = Mathf.Clamp01(current / max);
            }

            if (hpText != null)
            {
                hpText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, current))}";
            }
        }

        /// <summary>
        /// Kule upgrade edildiğinde can barını ve seçim çerçevesini yeniler, kısa görsel büyüme efekti oynatır.
        /// </summary>
        public void RefreshAfterUpgrade(int newUpgradeLevel)
        {
            if (tower != null && tower.Data != null)
            {
                UpdateHealthBar(tower.Data.CurrentHealth, tower.Data.MaxHealth);
            }

            UpdateUpgradeBadge(newUpgradeLevel);
            UpdateSelectionAppearance();

            if (gameObject.activeInHierarchy)
            {
                if (_upgradePunchCoroutine != null)
                {
                    StopCoroutine(_upgradePunchCoroutine);
                }
                _upgradePunchCoroutine = StartCoroutine(UpgradePunchCoroutine());
                StartCoroutine(SpawnUpgradeStatFeedbackCoroutine(newUpgradeLevel));
            }
        }

        private IEnumerator SpawnUpgradeStatFeedbackCoroutine(int newLevel)
        {
            GameObject fbObj = new GameObject("UpgradeFeedback", typeof(RectTransform), typeof(CanvasRenderer));
            fbObj.transform.SetParent(transform, false);
            fbObj.transform.SetAsLastSibling();

            RectTransform rt = fbObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(180f, 36f);
            Vector2 startPos = healthBarOffset + new Vector2(0f, 34f);
            Vector2 endPos = startPos + new Vector2(0f, 38f);
            rt.anchoredPosition = startPos;

            TMPro.TextMeshProUGUI tmp = fbObj.AddComponent<TMPro.TextMeshProUGUI>();
            tmp.text = $"Lv.{newLevel}  +DMG +SPD +HP";
            tmp.fontSize = 15f;
            tmp.fontStyle = TMPro.FontStyles.Bold;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(0.4f, 1f, 0.55f, 1f);
            tmp.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;

            float duration = 0.9f;
            float elapsed = 0f;
            Color c = tmp.color;

            while (elapsed < duration)
            {
                if (fbObj == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rt.anchoredPosition = Vector2.Lerp(startPos, endPos, 1f - Mathf.Pow(1f - t, 2f));
                if (t > 0.55f)
                {
                    c.a = Mathf.Clamp01(1f - ((t - 0.55f) / 0.45f));
                    tmp.color = c;
                }
                yield return null;
            }

            if (fbObj != null)
            {
                Destroy(fbObj);
            }
        }

        private IEnumerator UpgradePunchCoroutine()
        {
            Vector3 baseScale = Vector3.one;
            Vector3 peakScale = Vector3.one * 1.14f;
            float halfDur = 0.09f;
            float elapsed = 0f;

            while (elapsed < halfDur)
            {
                elapsed += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(baseScale, peakScale, Mathf.Clamp01(elapsed / halfDur));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDur)
            {
                elapsed += Time.unscaledDeltaTime;
                transform.localScale = Vector3.Lerp(peakScale, baseScale, Mathf.Clamp01(elapsed / halfDur));
                yield return null;
            }

            transform.localScale = baseScale;
            _upgradePunchCoroutine = null;
        }

        private void PlayDamageFlash()
        {
            if (!gameObject.activeInHierarchy || towerImage == null)
                return;

            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
            }

            _flashCoroutine = StartCoroutine(DamageFlashCoroutine());
        }

        private IEnumerator DamageFlashCoroutine()
        {
            towerImage.color = damageFlashColor;
            yield return new WaitForSeconds(flashDuration);
            towerImage.color = _originalColor;
            _flashCoroutine = null;
        }

        private void OnDestroy()
        {
            if (_selectionMaterialInstance != null)
            {
                Destroy(_selectionMaterialInstance);
                _selectionMaterialInstance = null;
            }
        }

        /// <summary>
        /// Kulenin seçili olup olmadığını ayarlar ve Shader Graph seçim efektini açıp kapatır.
        /// Efekt, kulenin 2D sprite silüetini alır ve kule ScriptableObject'indeki renkle outline border oluşturur.
        /// </summary>
        public void SetSelected(bool selected)
        {
            if (selectionOutline == null)
            {
                SetupSelectionOutline();
            }

            if (selectionOutline == null) return;

            if (_selectionFadeCoroutine != null)
            {
                StopCoroutine(_selectionFadeCoroutine);
                _selectionFadeCoroutine = null;
            }

            if (selected)
            {
                UpdateSelectionAppearance();
                selectionOutline.SetActive(true);
                if (gameObject.activeInHierarchy)
                {
                    _selectionFadeCoroutine = StartCoroutine(AnimateSelectionAppearance(true));
                }
                else
                {
                    if (_selectionCanvasGroup != null) _selectionCanvasGroup.alpha = 1f;
                    selectionOutline.transform.localScale = Vector3.one;
                }
            }
            else
            {
                if (gameObject.activeInHierarchy && selectionOutline.activeSelf)
                {
                    _selectionFadeCoroutine = StartCoroutine(AnimateSelectionAppearance(false));
                }
                else
                {
                    if (_selectionCanvasGroup != null) _selectionCanvasGroup.alpha = 0f;
                    selectionOutline.SetActive(false);
                    selectionOutline.transform.localScale = Vector3.one;
                }
            }
        }

        private void SetupSelectionOutline()
        {
            Transform existing = transform.Find("SelectionOutline");
            if (existing != null)
            {
                selectionOutline = existing.gameObject;
                _selectionCanvasGroup = selectionOutline.GetComponent<CanvasGroup>();
                _selectionImage = selectionOutline.GetComponent<Image>();
                ApplySelectionMaterial();
                UpdateSelectionAppearance();
                return;
            }

            GameObject outlineObj = new GameObject("SelectionOutline", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            outlineObj.transform.SetParent(transform, false);
            outlineObj.transform.SetAsFirstSibling(); // Kulenin arkasında silüet dış hat (outline border) olarak dursun

            RectTransform rt = outlineObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            _selectionImage = outlineObj.GetComponent<Image>();
            _selectionImage.raycastTarget = false;

            // Kule görselinin şeklini (sprite, fill, aspect) birebir devralır
            if (towerImage != null)
            {
                _selectionImage.sprite = towerImage.sprite;
                _selectionImage.type = towerImage.type;
                _selectionImage.preserveAspect = towerImage.preserveAspect;
            }

            _selectionCanvasGroup = outlineObj.GetComponent<CanvasGroup>();
            _selectionCanvasGroup.alpha = 0f;
            _selectionCanvasGroup.blocksRaycasts = false;
            _selectionCanvasGroup.interactable = false;

            selectionOutline = outlineObj;
            ApplySelectionMaterial();
            UpdateSelectionAppearance();
            selectionOutline.SetActive(false);
        }

        private void ApplySelectionMaterial()
        {
            if (_selectionImage == null) return;

            if (selectionShaderMaterial == null)
            {
                selectionShaderMaterial = Resources.Load<Material>("Materials/TowerSelectionMaterial");
#if UNITY_EDITOR
                if (selectionShaderMaterial == null)
                {
                    selectionShaderMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/TowerSelectionMaterial.mat");
                }
#endif
            }

            if (selectionShaderMaterial != null)
            {
                // Her kulenin ScriptableObject rengini diğer kuleleri etkilemeden yansıtabilmesi için bağımsız instance materyal
                if (_selectionMaterialInstance == null)
                {
                    _selectionMaterialInstance = Instantiate(selectionShaderMaterial);
                    _selectionMaterialInstance.name = $"{selectionShaderMaterial.name}_Instance_{gameObject.name}";
                }
                _selectionImage.material = _selectionMaterialInstance;
            }
            else
            {
                Sprite frameSprite = Resources.Load<Sprite>("Picture/User interfaces/game play area Ui/btn02");
                if (frameSprite != null)
                {
                    _selectionImage.sprite = frameSprite;
                    _selectionImage.type = Image.Type.Sliced;
                }
            }
        }

        /// <summary>
        /// Kulenin mevcut sprite'ını ve TowerData ScriptableObject'indeki seçim outline rengi, opaklığı ve kalınlığını günceller.
        /// </summary>
        public void UpdateSelectionAppearance()
        {
            if (_selectionImage == null) return;

            // 1. Kule sprite'ını senkronize et (Kulenin güncel silüet şeklini alsın)
            if (towerImage != null && towerImage.sprite != null)
            {
                _selectionImage.sprite = towerImage.sprite;
                _selectionImage.type = towerImage.type;
                _selectionImage.preserveAspect = towerImage.preserveAspect;
            }

            // 2. Renk, opaklık (opacity) ve kalınlık kule verisinden (TowerDataSO / TowerData) okunur
            Color outlineColor = selectionColor;
            float outlineOpacity = 0.9f;
            float outlineWidth = 0.035f;

            if (tower != null && tower.Data != null)
            {
                outlineColor = tower.Data.SelectionOutlineColor;
                outlineOpacity = tower.Data.OutlineOpacity;
                outlineWidth = tower.Data.OutlineWidth;
            }

            // Opaklık (opacity) ScriptableObject'teki değer ile birleştirilir
            Color finalBaseColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, outlineOpacity);

            // Canvas Image rengi (unpacked.color)
            _selectionImage.color = finalBaseColor;

            // RectTransform hizalamasını birebir kuleye sabitle
            RectTransform rt = _selectionImage.rectTransform;
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            // Shader instance materyal parametrelerini ayarla
            if (_selectionMaterialInstance != null)
            {
                _selectionMaterialInstance.SetColor("_BaseColor", finalBaseColor);
                _selectionMaterialInstance.SetColor("_RimColor", Color.Lerp(finalBaseColor, Color.white, 0.45f));
                _selectionMaterialInstance.SetColor("_CoreColor", new Color(outlineColor.r, outlineColor.g, outlineColor.b, outlineOpacity * 0.4f));
                _selectionMaterialInstance.SetFloat("_RingThickness", outlineWidth);
                if (towerImage != null && towerImage.sprite != null && towerImage.sprite.texture != null)
                {
                    _selectionMaterialInstance.SetTexture("_MainTex", towerImage.sprite.texture);
                }
            }
        }

        private IEnumerator AnimateSelectionAppearance(bool show)
        {
            if (selectionOutline == null) yield break;

            if (_selectionCanvasGroup == null)
            {
                _selectionCanvasGroup = selectionOutline.GetComponent<CanvasGroup>();
                if (_selectionCanvasGroup == null)
                {
                    _selectionCanvasGroup = selectionOutline.AddComponent<CanvasGroup>();
                }
            }

            float duration = show ? 0.16f : 0.12f;
            float startAlpha = _selectionCanvasGroup.alpha;
            float targetAlpha = show ? 1f : 0f;

            // Kule arkasından dışarıya doğru hafif ve gözü yormayan genişleme animasyonu
            Vector3 startScale = show ? Vector3.one * 0.94f : selectionOutline.transform.localScale;
            Vector3 targetScale = Vector3.one;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = show ? 1f - Mathf.Pow(1f - t, 3) : t * t; // EaseOutCubic / EaseInQuad

                _selectionCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                if (show)
                {
                    selectionOutline.transform.localScale = Vector3.Lerp(startScale, targetScale, ease);
                }
                yield return null;
            }

            _selectionCanvasGroup.alpha = targetAlpha;
            selectionOutline.transform.localScale = targetScale;

            if (!show)
            {
                selectionOutline.SetActive(false);
            }
            _selectionFadeCoroutine = null;
        }
    }
}
