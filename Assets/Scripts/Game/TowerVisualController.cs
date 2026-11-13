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

        private Coroutine _flashCoroutine;
        private Color _originalColor = Color.white;
        private GameObject _healthBarRoot;

        #region Properties
        public Tower Tower => tower;
        public GameObject HealthBarRoot => _healthBarRoot;
        public Image HpBarForeground => hpBarForeground;
        public TMPro.TextMeshProUGUI HpText => hpText;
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
    }
}
