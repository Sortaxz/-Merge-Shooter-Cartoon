using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Game;

namespace UI
{
    /// <summary>
    /// Ekranın alt kısmındaki ActionArea butonlarını (Dükkan, Kule Satın Alma, Kalkan/Savunma Yükseltme, Çöp Kutusu/Geri Dönüşüm)
    /// ve bunların oyun mekanikleriyle olan bağlantısını yöneten merkezi bileşen.
    /// </summary>
    [DisallowMultipleComponent]
    public class ActionAreaController : MonoBehaviour, IDropHandler
    {
        public static ActionAreaController Instance { get; private set; }

        [Header("1. Dükkan Butonu (Shop / Turuncu)")]
        [Tooltip("Mağaza penceresini açan dükkan butonu.")]
        [SerializeField] private Button shopBtn;
        [Tooltip("Açılacak ShoppingWindow nesnesi.")]
        [SerializeField] private GameObject shoppingWindow;

        [Header("2. Kule Satın Alma Butonu (Mor / 2000 Altın)")]
        [Tooltip("Yeni kule satın alma butonu.")]
        [SerializeField] private Button buyTowerBtn;
        [Tooltip("Satın alma bedeli metni (TextMeshProUGUI).")]
        [SerializeField] private TextMeshProUGUI buyTowerPriceText;
        [SerializeField] private int towerPrice = 2000;

        [Header("3. Savunma / Kalkan Yükseltme Butonu (Yeşil / 2300 Altın)")]
        [Tooltip("Kalkan ve savunmayı artıran yükseltme butonu.")]
        [SerializeField] private Button upgradeShieldBtn;
        [Tooltip("Kalkan yükseltme bedeli metni (TextMeshProUGUI).")]
        [SerializeField] private TextMeshProUGUI upgradeShieldPriceText;
        [SerializeField] private int shieldPrice = 2300;
        [SerializeField] private float shieldHealthBonus = 40f;

        [Header("4. Çöp Kutusu / Geri Dönüşüm Butonu (Sarı-Turuncu / Trash)")]
        [Tooltip("Kule silme ve geri dönüştürme butonu.")]
        [SerializeField] private Button trashBtn;
        [Tooltip("Silinen kule başına iade edilecek altın miktarı.")]
        [SerializeField] private int recycleRefundAmount = 1000;

        #region Events
        public static event Action OnShopOpened;
        public static event Action<Tower> OnTowerPurchased;
        public static event Action<float> OnShieldUpgraded;
        public static event Action<Tower, int> OnTowerRecycled;
        #endregion

        public int TowerPrice => towerPrice;
        public int ShieldPrice => shieldPrice;
        public int RecycleRefundAmount => recycleRefundAmount;
        public RectTransform TrashRectTransform => trashBtn != null ? trashBtn.GetComponent<RectTransform>() : null;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureReferences();
        }

        private void Start()
        {
            WireButtons();
            UpdatePriceLabels();
        }

        private void OnDestroy()
        {
            UnwireButtons();
        }

        /// <summary>
        /// Sahnedeki buton ve pencere referanslarını otomatik tespit eder.
        /// </summary>
        public void EnsureReferences()
        {
            // 1. ShopBtn
            if (shopBtn == null)
            {
                Transform t = transform.Find("ShopBtn");
                if (t != null) shopBtn = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
            }

            // 2. BuyBtn
            if (buyTowerBtn == null)
            {
                Transform t = transform.Find("BuyBtn");
                if (t != null) buyTowerBtn = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
            }
            if (buyTowerPriceText == null && buyTowerBtn != null)
            {
                buyTowerPriceText = buyTowerBtn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // 3. UpgradeBtn
            if (upgradeShieldBtn == null)
            {
                Transform t = transform.Find("UpgradeBtn");
                if (t != null) upgradeShieldBtn = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
            }
            if (upgradeShieldPriceText == null && upgradeShieldBtn != null)
            {
                upgradeShieldPriceText = upgradeShieldBtn.GetComponentInChildren<TextMeshProUGUI>();
            }

            // 4. TrashBtn
            if (trashBtn == null)
            {
                Transform t = transform.Find("TrashBtn");
                if (t != null) trashBtn = t.GetComponent<Button>() ?? t.gameObject.AddComponent<Button>();
            }

            // 5. ShoppingWindow
            if (shoppingWindow == null)
            {
                GameObject sw = GameObject.Find("ShoppingWindow");
                if (sw == null)
                {
                    GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i].name == "ShoppingWindow" && all[i].scene == gameObject.scene)
                        {
                            sw = all[i];
                            break;
                        }
                    }
                }
                if (sw != null) shoppingWindow = sw;
            }
        }

        private void WireButtons()
        {
            if (shopBtn != null)
            {
                shopBtn.onClick.RemoveListener(OpenShop);
                shopBtn.onClick.AddListener(OpenShop);
            }

            if (buyTowerBtn != null)
            {
                buyTowerBtn.onClick.RemoveListener(BuyTower);
                buyTowerBtn.onClick.AddListener(BuyTower);
            }

            if (upgradeShieldBtn != null)
            {
                upgradeShieldBtn.onClick.RemoveListener(UpgradeShieldDefense);
                upgradeShieldBtn.onClick.AddListener(UpgradeShieldDefense);
            }

            if (trashBtn != null)
            {
                trashBtn.onClick.RemoveListener(OnTrashButtonClicked);
                trashBtn.onClick.AddListener(OnTrashButtonClicked);
            }

            // ShoppingWindow altındaki CloseButton'a da otomatik kapatma dinleyicisi bağla
            if (shoppingWindow != null)
            {
                Button closeBtn = shoppingWindow.GetComponentInChildren<Button>(true);
                if (closeBtn != null)
                {
                    closeBtn.onClick.RemoveListener(CloseShop);
                    closeBtn.onClick.AddListener(CloseShop);
                }
            }
        }

        private void UnwireButtons()
        {
            if (shopBtn != null) shopBtn.onClick.RemoveListener(OpenShop);
            if (buyTowerBtn != null) buyTowerBtn.onClick.RemoveListener(BuyTower);
            if (upgradeShieldBtn != null) upgradeShieldBtn.onClick.RemoveListener(UpgradeShieldDefense);
            if (trashBtn != null) trashBtn.onClick.RemoveListener(OnTrashButtonClicked);
        }

        private void UpdatePriceLabels()
        {
            if (buyTowerPriceText != null)
            {
                buyTowerPriceText.text = towerPrice.ToString();
            }
            if (upgradeShieldPriceText != null)
            {
                upgradeShieldPriceText.text = shieldPrice.ToString();
            }
        }

        #region 1. Dükkan (Shop) İşlemleri
        /// <summary>
        /// Mağaza ekranını açar.
        /// </summary>
        public void OpenShop()
        {
            AnimateButtonClick(shopBtn);

            if (shoppingWindow != null)
            {
                shoppingWindow.SetActive(true);
                OnShopOpened?.Invoke();
                Debug.Log($"[{nameof(ActionAreaController)}] Mağaza (ShoppingWindow) açıldı.");
            }
            else
            {
                // Fallback: UIManager
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.OpenScreen(ScreenType.Shop);
                    OnShopOpened?.Invoke();
                }
                else
                {
                    Debug.LogWarning($"[{nameof(ActionAreaController)}] ShoppingWindow nesnesi bulunamadı!");
                }
            }
        }

        /// <summary>
        /// Mağaza ekranını kapatır.
        /// </summary>
        public void CloseShop()
        {
            if (shoppingWindow != null)
            {
                shoppingWindow.SetActive(false);
                Debug.Log($"[{nameof(ActionAreaController)}] Mağaza (ShoppingWindow) kapatıldı.");
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.CloseScreen(ScreenType.Shop);
            }
        }
        #endregion

        #region 2. Kule Satın Alma (Buy Tower) İşlemleri
        /// <summary>
        /// 2000 Altın karşılığında MergeGrid üzerinde boş bir slota Tier 1 yeni kule satın alıp yerleştirir.
        /// </summary>
        public void BuyTower()
        {
            AnimateButtonClick(buyTowerBtn);

            // Altın kontrolü
            if (CurrencyManager.Instance != null && !CurrencyManager.Instance.HasEnoughGold(towerPrice))
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] Yetersiz altın! Gerekli: {towerPrice}, Mevcut: {CurrencyManager.Instance.CurrentGold}");
                TriggerShakeAnimation(buyTowerBtn);
                return;
            }

            // Boş grid slotu kontrolü
            if (GameManager.Instance == null)
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] GameManager bulunamadı!");
                return;
            }

            Transform emptySlot = GameManager.Instance.GetEmptyGridSlot();
            if (emptySlot == null)
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] Izgarada boş slot bulunamadı! Kule üretilemiyor.");
                TriggerShakeAnimation(buyTowerBtn);
                return;
            }

            // Altını harca
            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.SpendGold(towerPrice, true);
            }

            // Kuleyi boş slota oluştur
            Tower newTower = GameManager.Instance.CreateTowerOnEmptySlot();
            if (newTower != null)
            {
                OnTowerPurchased?.Invoke(newTower);
                Debug.Log($"[{nameof(ActionAreaController)}] {towerPrice} Altın karşılığında yeni kule satın alındı: {newTower.name} -> {emptySlot.name}");
            }
        }
        #endregion

        #region 3. Savunma & Kalkan Yükseltme (Upgrade Shield) İşlemleri
        /// <summary>
        /// 2300 Altın karşılığında hattaki kulelerin canını fuller, zırh/kalkan seviyesini yükseltir ve hasar direncini artırır.
        /// </summary>
        public void UpgradeShieldDefense()
        {
            AnimateButtonClick(upgradeShieldBtn);

            // Altın kontrolü
            if (CurrencyManager.Instance != null && !CurrencyManager.Instance.HasEnoughGold(shieldPrice))
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] Yetersiz altın! Gerekli: {shieldPrice}, Mevcut: {CurrencyManager.Instance.CurrentGold}");
                TriggerShakeAnimation(upgradeShieldBtn);
                return;
            }

            if (GameManager.Instance == null)
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] GameManager bulunamadı!");
                return;
            }

            // Altını harca
            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.SpendGold(shieldPrice, true);
            }

            // Aktif hatta bulunan tüm kulelerin canını doldur ve kalkan/maksimum can bonusu ekle
            int upgradedCount = 0;
            if (GameManager.Instance.ActiveSlots != null)
            {
                for (int i = 0; i < GameManager.Instance.ActiveSlots.Count; i++)
                {
                    Tower towerInLane = GameManager.Instance.GetTowerAtActiveSlot(i);
                    if (towerInLane != null && towerInLane.gameObject.activeInHierarchy)
                    {
                        var health = towerInLane.HealthController;
                        if (health != null && !health.IsDead)
                        {
                            health.IncreaseMaxHealth(shieldHealthBonus, true);
                            health.Heal(health.MaxHealth);
                            upgradedCount++;
                        }
                    }
                }
            }

            OnShieldUpgraded?.Invoke(shieldHealthBonus);
            Debug.Log($"[{nameof(ActionAreaController)}] {shieldPrice} Altın karşılığında kalkan & savunma yükseltildi! {upgradedCount} aktif kule güçlendirildi (+{shieldHealthBonus} Maksimum Can/Kalkan).");
        }
        #endregion

        #region 4. Çöp Kutusu & Geri Dönüşüm (Recycle / Trash) İşlemleri
        /// <summary>
        /// Çöp kutusu butonuna tıklandığında grid üzerindeki en düşük seviyeli gereksiz bir kuleyi silip altın iadesi yapar.
        /// </summary>
        public void OnTrashButtonClicked()
        {
            AnimateButtonClick(trashBtn);

            Tower towerToRecycle = FindLowestTierGridTower();
            if (towerToRecycle != null)
            {
                RecycleTower(towerToRecycle);
            }
            else
            {
                Debug.Log($"[{nameof(ActionAreaController)}] Izgarada geri dönüştürülecek kule bulunamadı. Silmek istediğiniz kuleyi bu butonun üzerine sürükleyip bırakabilirsiniz!");
                TriggerShakeAnimation(trashBtn);
            }
        }

        /// <summary>
        /// Sürüklenen bir kule çöp kutusunun üzerine bırakıldığında tetiklenir (IDropHandler).
        /// </summary>
        public void OnDrop(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerDrag == null) return;

            Tower tower = eventData.pointerDrag.GetComponent<Tower>() ?? eventData.pointerDrag.GetComponentInParent<Tower>();
            if (tower != null)
            {
                RecycleTower(tower);
            }
        }

        /// <summary>
        /// Sürükleme bitişinde imleç koordinatının çöp kutusu üzerinde olup olmadığını doğrular.
        /// </summary>
        public bool TryRecycleDroppedTower(Vector2 screenPoint, Tower tower)
        {
            if (tower == null || trashBtn == null) return false;

            RectTransform trashRt = trashBtn.GetComponent<RectTransform>();
            if (trashRt != null && RectTransformUtility.RectangleContainsScreenPoint(trashRt, screenPoint, null))
            {
                RecycleTower(tower);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Belirtilen kuleyi yok eder, slottan çıkarır ve oyuncuya altın iade eder.
        /// </summary>
        public void RecycleTower(Tower tower)
        {
            if (tower == null) return;

            int refund = recycleRefundAmount;
            if (tower.Data != null && tower.Data.Tier > 1)
            {
                // Üst seviye kulelerde daha yüksek altın iadesi
                refund = recycleRefundAmount * tower.Data.Tier;
            }

            // Altın iadesi ekle
            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.AddGold(refund, true);
            }

            // Kuleyi slottan temizle ve yok et
            if (tower.MovementController != null)
            {
                tower.MovementController.StopSnapAnimation();
            }

            OnTowerRecycled?.Invoke(tower, refund);
            Debug.Log($"[{nameof(ActionAreaController)}] Kule geri dönüştürüldü ({tower.name}, Tier {tower.Data?.Tier}) -> +{refund} Altın iade edildi!");

            Destroy(tower.gameObject);
            AnimateButtonClick(trashBtn);
        }

        /// <summary>
        /// MergeGrid üzerindeki en düşük seviyeli (aktif savaş slotunda olmayan) kuleyi bulur.
        /// </summary>
        private Tower FindLowestTierGridTower()
        {
            if (GameManager.Instance == null || GameManager.Instance.GridSlots == null) return null;

            Tower lowestTower = null;
            int lowestTier = int.MaxValue;

            for (int i = 0; i < GameManager.Instance.GridSlots.Length; i++)
            {
                Transform slot = GameManager.Instance.GridSlots[i];
                if (slot == null) continue;

                Tower t = slot.GetComponentInChildren<Tower>();
                if (t != null && t.gameObject.activeInHierarchy)
                {
                    int tier = t.Data != null ? t.Data.Tier : 1;
                    if (tier < lowestTier)
                    {
                        lowestTier = tier;
                        lowestTower = t;
                    }
                }
            }

            return lowestTower;
        }
        #endregion

        #region Animasyon & Görsel Efektler
        private void AnimateButtonClick(Button btn)
        {
            if (btn == null) return;
            StartCoroutine(PunchScaleRoutine(btn.transform));
        }

        private void TriggerShakeAnimation(Button btn)
        {
            if (btn == null) return;
            StartCoroutine(ShakeRoutine(btn.transform));
        }

        private IEnumerator PunchScaleRoutine(Transform target)
        {
            Vector3 originalScale = Vector3.one;
            Vector3 punchScale = originalScale * 0.88f;

            float elapsed = 0f;
            float dur = 0.08f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(originalScale, punchScale, elapsed / dur);
                yield return null;
            }

            elapsed = 0f;
            dur = 0.12f;
            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                target.localScale = Vector3.Lerp(punchScale, originalScale, elapsed / dur);
                yield return null;
            }

            target.localScale = originalScale;
        }

        private IEnumerator ShakeRoutine(Transform target)
        {
            Vector3 originalPos = target.localPosition;
            float elapsed = 0f;
            float dur = 0.22f;
            float intensity = 10f;

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float x = UnityEngine.Random.Range(-intensity, intensity);
                target.localPosition = originalPos + new Vector3(x, 0f, 0f);
                yield return null;
            }

            target.localPosition = originalPos;
        }
        #endregion
    }
}
