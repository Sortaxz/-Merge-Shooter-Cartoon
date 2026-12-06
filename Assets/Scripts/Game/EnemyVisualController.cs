using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Düşmanın görsel öğelerini (Can Barı UI, Hasar Parlaması ve Ölüm VFX Animasyonu) yöneten bileşen.
    /// Can barını dinamik oluşturur, hasar aldığında Sprite'ı flaşlatır ve öldüğünde 20 karelik patlama efektini oynatır.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyVisualController : MonoBehaviour
    {
        [Header("Referanslar")]
        [SerializeField] private Enemy enemy;
        [SerializeField] private Image enemyImage;
        [SerializeField] private Collider2D enemyCollider;

        [Header("Can Barı (Health Bar)")]
        [SerializeField] private bool autoCreateHealthBar = true;
        [SerializeField] private Vector2 healthBarOffset = new Vector2(0f, 65f);
        [SerializeField] private Vector2 healthBarSize = new Vector2(80f, 12f);
        [SerializeField] private Image hpBarBackground;
        [SerializeField] private Image hpBarForeground;
        [SerializeField] private TMPro.TextMeshProUGUI hpText;

        [Header("Hasar Flaş Efekti (Damage Flash)")]
        [SerializeField] private Color damageFlashColor = new Color(1f, 0.3f, 0.3f, 1f);
        [SerializeField] private float flashDuration = 0.08f;

        [Header("Ölüm Efekti (Death FX)")]
        [SerializeField] private float deathAnimFps = 25f;
        [SerializeField] private Sprite[] deathFrames;

        [Header("Dissolve & Yanan Kenar Efekti")]
        [SerializeField] private bool useDissolveEffect = true;
        [SerializeField] private float dissolveDuration = 0.5f;
        [SerializeField] private Material dissolveMaterial;

        private Coroutine _flashCoroutine;
        private Coroutine _deathCoroutine;
        private Coroutine _dissolveCoroutine;
        private Color _originalColor = Color.white;
        private Material _originalMaterial;
        private Material _instanceDissolveMat;
        private GameObject _healthBarRoot;
        private Image _fxRenderer;
        private bool _rewardGranted = false;

        private void Awake()
        {
            if (enemy == null)
            {
                enemy = GetComponent<Enemy>();
            }
            if (enemyImage == null)
            {
                enemyImage = GetComponent<Image>();
            }
            if (enemyCollider == null)
            {
                enemyCollider = GetComponent<Collider2D>();
            }

            if (enemyImage != null)
            {
                _originalColor = enemyImage.color;
                _originalMaterial = enemyImage.material;
            }

            LoadDeathFramesIfNeeded();
            SetupHealthBar();
        }

        private void OnEnable()
        {
            RegisterEvents();
        }

        private void OnDisable()
        {
            UnregisterEvents();
        }

        public void Initialize(Enemy parentEnemy)
        {
            enemy = parentEnemy;
            _rewardGranted = false;
            if (enemyImage != null)
            {
                _originalColor = enemyImage.color;
                if (_originalMaterial != null)
                {
                    enemyImage.material = _originalMaterial;
                }
                enemyImage.enabled = true;
            }
            if (enemyCollider != null)
            {
                enemyCollider.enabled = true;
            }

            LoadDeathFramesIfNeeded();
            SetupHealthBar();
            UpdateHealthBar(enemy != null && enemy.Data != null ? enemy.Data.CurrentHealth : 1f, 
                           enemy != null && enemy.Data != null ? enemy.Data.MaxHealth : 1f);
        }

        private void RegisterEvents()
        {
            if (enemy != null && enemy.HealthController != null)
            {
                enemy.HealthController.OnHealthChanged += HandleHealthChanged;
                enemy.HealthController.OnDamageTaken += HandleDamageTaken;
                enemy.HealthController.OnDamageBlocked += HandleDamageBlocked;
                enemy.HealthController.OnDeath += HandleDeath;
            }
        }

        private void UnregisterEvents()
        {
            if (enemy != null && enemy.HealthController != null)
            {
                enemy.HealthController.OnHealthChanged -= HandleHealthChanged;
                enemy.HealthController.OnDamageTaken -= HandleDamageTaken;
                enemy.HealthController.OnDamageBlocked -= HandleDamageBlocked;
                enemy.HealthController.OnDeath -= HandleDeath;
            }
        }

        private void LoadDeathFramesIfNeeded()
        {
            if (deathFrames != null && deathFrames.Length > 0)
                return;

            List<Sprite> frames = new List<Sprite>();
            for (int i = 0; i < 20; i++)
            {
                string frameName = $"Picture/Dead fx/EnemyDieFx-EnemyDieFx_{i:D2}";
                Sprite s = Resources.Load<Sprite>(frameName);
                if (s == null)
                {
                    // Fallback to loading all sprites in the Dead fx folder
                    Sprite[] loaded = Resources.LoadAll<Sprite>("Picture/Dead fx");
                    if (loaded != null && loaded.Length > 0)
                    {
                        frames.AddRange(loaded);
                        break;
                    }
                }
                else
                {
                    frames.Add(s);
                }
            }

            deathFrames = frames.ToArray();
        }

        private void SetupHealthBar()
        {
            if (!autoCreateHealthBar && hpBarForeground != null)
                return;

            Transform existingBar = transform.Find("HealthBar");
            if (existingBar != null)
            {
                _healthBarRoot = existingBar.gameObject;
                if (hpBarBackground == null) hpBarBackground = existingBar.Find("BG")?.GetComponent<Image>();
                if (hpBarForeground == null) hpBarForeground = existingBar.Find("FG")?.GetComponent<Image>();
                if (hpText == null) hpText = existingBar.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            }

            Sprite bgSprite = Resources.Load<Sprite>("Picture/User interfaces/enemy hp bar/enemy hp bar bg");
            Sprite fgSprite = Resources.Load<Sprite>("Picture/User interfaces/enemy hp bar/enemy hp bar fg");

            if (_healthBarRoot == null)
            {
                // Kök Can Barı GameObject'i
                _healthBarRoot = new GameObject("HealthBar", typeof(RectTransform));
                _healthBarRoot.transform.SetParent(transform, false);
                RectTransform rootRect = _healthBarRoot.GetComponent<RectTransform>();
                rootRect.anchoredPosition = healthBarOffset;
                rootRect.sizeDelta = healthBarSize;

                // Arkaplan
                GameObject bgObj = new GameObject("BG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                bgObj.transform.SetParent(_healthBarRoot.transform, false);
                RectTransform bgRect = bgObj.GetComponent<RectTransform>();
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.sizeDelta = Vector2.zero;
                hpBarBackground = bgObj.GetComponent<Image>();

                // Ön plan (Dolgu)
                GameObject fgObj = new GameObject("FG", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                fgObj.transform.SetParent(_healthBarRoot.transform, false);
                RectTransform fgRect = fgObj.GetComponent<RectTransform>();
                fgRect.anchorMin = Vector2.zero;
                fgRect.anchorMax = Vector2.one;
                fgRect.sizeDelta = Vector2.zero;
                hpBarForeground = fgObj.GetComponent<Image>();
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
                    hpText.fontSize = 11f;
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

        private void UpdateHealthBar(float current, float max)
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
        /// Düşman sersemletildiğinde (Stun) sarı / elektrik yanıp sönme efekti oynatır.
        /// </summary>
        public void ApplyStunVisual(float duration)
        {
            if (duration <= 0f) return;

            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
            }

            if (gameObject.activeInHierarchy && enemyImage != null)
            {
                _flashCoroutine = StartCoroutine(StunFlashCoroutine(duration));
            }
        }

        private IEnumerator StunFlashCoroutine(float duration)
        {
            float elapsed = 0f;
            Color stunColor = new Color(1f, 0.9f, 0.2f, 1f); // Elektrik / sersemletme sarısı

            while (elapsed < duration)
            {
                elapsed += 0.1f;
                enemyImage.color = (Mathf.FloorToInt(elapsed * 10f) % 2 == 0) ? stunColor : _originalColor;
                yield return new WaitForSeconds(0.1f);
            }

            enemyImage.color = _originalColor;
            _flashCoroutine = null;
        }

        private void HandleDamageTaken(float netDamage, float remainingHealth)
        {
            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
            }

            if (gameObject.activeInHierarchy && enemyImage != null)
            {
                _flashCoroutine = StartCoroutine(DamageFlashCoroutine());
            }
        }

        private void HandleDamageBlocked()
        {
            // Bloklama durumunda sarı/cyan kısa parlama
            if (_flashCoroutine != null)
            {
                StopCoroutine(_flashCoroutine);
            }

            if (gameObject.activeInHierarchy && enemyImage != null)
            {
                _flashCoroutine = StartCoroutine(BlockFlashCoroutine());
            }
        }

        private IEnumerator DamageFlashCoroutine()
        {
            enemyImage.color = damageFlashColor;
            yield return new WaitForSeconds(flashDuration);
            enemyImage.color = _originalColor;
            _flashCoroutine = null;
        }

        private IEnumerator BlockFlashCoroutine()
        {
            enemyImage.color = new Color(0.4f, 0.8f, 1f, 1f); // Bloklama rengi
            yield return new WaitForSeconds(flashDuration);
            enemyImage.color = _originalColor;
            _flashCoroutine = null;
        }

        private void HandleDeath()
        {
            GrantDeathRewardsImmediate();

            if (_deathCoroutine != null)
                return;

            if (gameObject.activeInHierarchy)
            {
                _deathCoroutine = StartCoroutine(DeathAnimationCoroutine());
            }
            else
            {
                FinishDeath();
            }
        }

        private void GrantDeathRewardsImmediate()
        {
            if (_rewardGranted || enemy == null || enemy.Data == null)
                return;

            _rewardGranted = true;

            int baseGold = enemy.Data.GoldReward;
            int gold = (GameManager.Instance != null && GameManager.Instance.EconomySettings != null)
                ? GameManager.Instance.EconomySettings.CalculateEnemyKillGold(baseGold)
                : baseGold;

            int gems = 0;
            if (enemy.Data.GemDropChance > 0f && UnityEngine.Random.Range(0f, 100f) <= enemy.Data.GemDropChance)
            {
                gems = Mathf.Max(1, enemy.Data.GemReward);
            }

            if (CurrencyManager.Instance != null)
            {
                if (gold > 0) CurrencyManager.Instance.AddGold(gold, false);
                if (gems > 0) CurrencyManager.Instance.AddGems(gems, false);
            }

            if (RewardVFXManager.Instance != null)
            {
                RewardVFXManager.Instance.ShowTopBarRewardPopup(gold, gems);
            }
        }

        private IEnumerator DeathAnimationCoroutine()
        {
            // 1. Collider ve can barını kapat
            if (enemyCollider != null) enemyCollider.enabled = false;
            if (_healthBarRoot != null) _healthBarRoot.SetActive(false);

            // 2. Ödül artık ölüm anında anında kasaya işlenir (bkz. GrantDeathRewardsImmediate)

            // 3. Dissolve Shader Efekti Başlat
            if (useDissolveEffect && enemyImage != null && enemyImage.gameObject.activeInHierarchy)
            {
                if (_dissolveCoroutine != null) StopCoroutine(_dissolveCoroutine);
                _dissolveCoroutine = StartCoroutine(DissolveEffectCoroutine());
            }

            // 4. Ölüm animasyonu (Flipbook FX) oynat
            if (deathFrames != null && deathFrames.Length > 0)
            {
                GameObject fxObj = new GameObject("DeathFX", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                fxObj.transform.SetParent(transform, false);
                RectTransform fxRect = fxObj.GetComponent<RectTransform>();
                fxRect.anchoredPosition = Vector2.zero;
                fxRect.sizeDelta = new Vector2(150f, 150f);

                _fxRenderer = fxObj.GetComponent<Image>();
                float frameDuration = 1f / Mathf.Max(1f, deathAnimFps);

                for (int i = 0; i < deathFrames.Length; i++)
                {
                    if (deathFrames[i] != null && _fxRenderer != null)
                    {
                        _fxRenderer.sprite = deathFrames[i];
                    }
                    yield return new WaitForSeconds(frameDuration);
                }

                if (fxObj != null)
                {
                    Destroy(fxObj);
                }
            }
            else
            {
                // Flipbook yoksa dissolve süresi kadar bekle
                yield return new WaitForSeconds(dissolveDuration);
            }

            if (_dissolveCoroutine != null)
            {
                yield return _dissolveCoroutine;
            }

            FinishDeath();
        }

        private IEnumerator DissolveEffectCoroutine()
        {
            if (enemyImage == null) yield break;

            if (_instanceDissolveMat == null)
            {
                if (dissolveMaterial != null)
                {
                    _instanceDissolveMat = new Material(dissolveMaterial);
                }
                else
                {
                    Shader s = Shader.Find("Custom/EnemyDissolve");
                    if (s != null)
                    {
                        _instanceDissolveMat = new Material(s);
                    }
                }
            }

            if (_instanceDissolveMat != null)
            {
                enemyImage.material = _instanceDissolveMat;
                float elapsed = 0f;
                float duration = Mathf.Max(0.1f, dissolveDuration);

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float progress = Mathf.Clamp01(elapsed / duration);
                    _instanceDissolveMat.SetFloat("_DissolveAmount", progress);
                    yield return null;
                }
                _instanceDissolveMat.SetFloat("_DissolveAmount", 1f);
            }

            if (enemyImage != null)
            {
                enemyImage.enabled = false;
            }
        }

        private void FinishDeath()
        {
            GrantDeathRewardsImmediate();

            if (enemy != null && enemy.Data != null)
            {
                Debug.Log($"[{nameof(EnemyVisualController)}] {enemy.Data.EnemyName} öldü! Kazanılan Ödül: +{enemy.Data.GoldReward} Altın, +{enemy.Data.ScoreReward} Skor.");
            }

            // Düşmanı factory listesinden ve sahneden kaldır (B12)
            if (enemy != null)
            {
                GameManager.Instance?.GameFactory?.RemoveEnemy(enemy);
            }
            gameObject.SetActive(false);
        }
    }
}

