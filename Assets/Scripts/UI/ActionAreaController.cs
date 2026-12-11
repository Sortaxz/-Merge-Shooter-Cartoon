using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Game;
using Game.Data;

namespace UI
{
    /// <summary>
    /// Pasif (interactable = false) butonlara yapılan tıklamaları yakalayarak
    /// oyuncuya neden işlem yapamadığını gösteren çift katmanlı UX yardımcı bileşeni.
    /// </summary>
    public class DisabledButtonClickForwarder : MonoBehaviour, IPointerClickHandler
    {
        private Button _button;
        private Action _onDisabledClick;

        public void Initialize(Button button, Action onDisabledClick)
        {
            _button = button;
            _onDisabledClick = onDisabledClick;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_button != null && !_button.interactable)
            {
                _onDisabledClick?.Invoke();
            }
        }
    }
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

        [Header("2. Kule Satın Alma Butonu (BuyBtn)")]
        [Tooltip("Yeni kule satın alma butonu.")]
        [SerializeField] private Button buyTowerBtn;
        [Tooltip("Satın alınacak kulenin dinamik ikonu.")]
        [SerializeField] private Image buyTowerIconImage;
        [Tooltip("Satın alma bedeli metni (TextMeshProUGUI).")]
        [SerializeField] private TextMeshProUGUI buyTowerPriceText;
        [Tooltip("Satın alınacak kulenin Tier bilgisi etiketi (Örn: Tier 1, Tier 2).")]
        [SerializeField] private TextMeshProUGUI buyTierInfoText;
        [SerializeField] private int towerPrice = 50;

        [Header("3. Kule Geliştirme Butonu (UpgradeBtn)")]
        [Tooltip("Seçili kulenin kalkan/can ve saldırı özelliklerini yükselten buton.")]
        [SerializeField] private Button upgradeShieldBtn;
        [Tooltip("Seçili kulenin veya kalkanın ikonu.")]
        [SerializeField] private Image upgradeIconImage;
        [Tooltip("Upgrade bedeli metni (TextMeshProUGUI).")]
        [SerializeField] private TextMeshProUGUI upgradeShieldPriceText;
        [Tooltip("Upgrade seviye geçişi bilgisi (Örn: T1 Lv.1 -> 2).")]
        [SerializeField] private TextMeshProUGUI upgradeLevelInfoText;
        [SerializeField] private int shieldPrice = 40;
        [SerializeField] private float shieldHealthBonus = 40f;

        [Header("4. Çöp Kutusu / Geri Dönüşüm Butonu (TrashBtn)")]
        [Tooltip("Kule silme ve geri dönüştürme butonu.")]
        [SerializeField] private Button trashBtn;
        [Tooltip("EconomySettings yoksa kullanılacak varsayılan iade miktarı.")]
        [SerializeField] private int recycleRefundAmount = 25;

        [Header("5. Buton Durum Renkleri & Görünüm")]
        [SerializeField] private Color affordableTextColor = Color.white;
        [SerializeField] private Color unaffordableTextColor = new Color(1f, 0.56f, 0.54f, 1f);
        [SerializeField] private Color maxLevelTextColor = new Color(1f, 0.85f, 0.25f, 1f);
        [Range(0.2f, 1f)]
        [SerializeField] private float disabledButtonAlpha = 0.68f;

        [Header("6. Uyarı & Bildirim (Toast Banner UI)")]
        [SerializeField] private GameObject warningToastPanel;
        [SerializeField] private TextMeshProUGUI warningToastText;

        #region Events
        public static event Action OnShopOpened;
        public static event Action OnShopClosed;
        public static event Action<Tower> OnTowerPurchased;
        public static event Action<float> OnShieldUpgraded;
        public static event Action<Tower, int> OnTowerShieldUpgraded;
        public static event Action<Tower, int> OnTowerRecycled;
        public static event Action<string> OnWarningOccurred;
        #endregion

        #region Properties
        public int TowerPrice => towerPrice;
        public int ShieldPrice => shieldPrice;
        public int RecycleRefundAmount => recycleRefundAmount;
        public RectTransform TrashRectTransform => trashBtn != null ? trashBtn.GetComponent<RectTransform>() : null;
        public Tower SelectedTower => Tower.SelectedTower;
        public Button UpgradeShieldBtn => upgradeShieldBtn;
        public Button BuyTowerBtn => buyTowerBtn;
        public Button ShopBtn => shopBtn;
        public GameObject ShoppingWindow => shoppingWindow;
        #endregion

        private Coroutine _toastCoroutine;
        private CanvasGroup _buyCanvasGroup;
        private CanvasGroup _upgradeCanvasGroup;
        private Sprite _defaultBuyIconSprite;
        private Sprite _defaultUpgradeIconSprite;
        private string _lastBuyFailReason = string.Empty;
        private string _lastUpgradeFailReason = string.Empty;
        private bool _isProcessingUpgradeClick = false;
        private bool _isProcessingBuyClick = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // Eğer mevcut Instance Canvas dışındaysa (root nesne) ve bu nesne Canvas içindeyse (ör. BottomArea altında),
                // root nesneyi temizle ve bu nesneyi geçerli Instance yap.
                if (transform.parent != null && Instance.transform.parent == null)
                {
                    Destroy(Instance.gameObject);
                    Instance = this;
                }
                else
                {
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                Instance = this;
            }

            EnsureReferences();
            HideWarningMessageImmediate();
            AdjustChildAnchorsAndAspect();
            SubscribeEvents();
        }

        private void OnEnable()
        {
            SubscribeEvents();
            RefreshAllActionStates();
        }

        private void Start()
        {
            HideWarningMessageImmediate();
            WireButtons();
            RefreshAllActionStates();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            UnsubscribeEvents();
            UnwireButtons();
        }

        public void SubscribeEvents()
        {
            UnsubscribeEvents();
            Tower.OnTowerSelected += HandleTowerSelected;
            Tower.OnTowerDeselected += HandleTowerDeselected;
            CurrencyManager.OnGoldChanged += HandleGoldChanged;
            GameManager.OnBuyOfferChanged += HandleBuyOfferChanged;
            GameManager.OnBoardSlotsChanged += HandleBoardSlotsChanged;
            GameManager.OnWaveChanged += HandleWaveChanged;
            GameManager.OnPhaseChanged += HandlePhaseChanged;
            GameManager.OnTowerUpgradedGlobal += HandleTowerUpgraded;
        }

        public void UnsubscribeEvents()
        {
            Tower.OnTowerSelected -= HandleTowerSelected;
            Tower.OnTowerDeselected -= HandleTowerDeselected;
            CurrencyManager.OnGoldChanged -= HandleGoldChanged;
            GameManager.OnBuyOfferChanged -= HandleBuyOfferChanged;
            GameManager.OnBoardSlotsChanged -= HandleBoardSlotsChanged;
            GameManager.OnWaveChanged -= HandleWaveChanged;
            GameManager.OnPhaseChanged -= HandlePhaseChanged;
            GameManager.OnTowerUpgradedGlobal -= HandleTowerUpgraded;
        }

        private bool IsDestroyedAndUnsubscribe()
        {
            if (this == null)
            {
                UnsubscribeEvents();
                return true;
            }
            return false;
        }

        private void HandleTowerSelected(Tower tower)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            HideWarningMessageImmediate();
            UpdateUpgradeButtonInteractable();
        }

        private void HandleTowerDeselected(Tower tower)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            UpdateUpgradeButtonInteractable();
        }

        private void HandleGoldChanged(int newGold, int delta)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            RefreshAllActionStates();
        }

        private void HandleBuyOfferChanged(TowerDataSO offer, int price)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            UpdateBuyButtonState();
        }

        private void HandleBoardSlotsChanged()
        {
            if (IsDestroyedAndUnsubscribe()) return;
            HideWarningMessageImmediate();
            UpdateBuyButtonState();
        }

        private void HandleWaveChanged(int wave, int totalWaves, bool isBoss)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            UpdateBuyButtonState();
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            HideWarningMessageImmediate();
            RefreshAllActionStates();
        }

        private void HandleTowerUpgraded(Tower tower)
        {
            if (IsDestroyedAndUnsubscribe()) return;
            if (tower == SelectedTower)
            {
                UpdateUpgradeButtonInteractable();
            }
        }

        private static Button GetOrAddButton(Transform t)
        {
            if (t == null) return null;
            Button btn = t.GetComponent<Button>();
            if (btn == null)
            {
                btn = t.gameObject.AddComponent<Button>();
            }
            return btn;
        }

        /// <summary>
        /// Sahnedeki buton ve pencere referanslarını otomatik tespit eder.
        /// </summary>
        public void EnsureReferences()
        {
            // 1. ShopBtn
            if (shopBtn == null)
            {
                shopBtn = GetOrAddButton(transform.Find("ShopBtn"));
            }

            // 2. BuyBtn
            if (buyTowerBtn == null)
            {
                buyTowerBtn = GetOrAddButton(transform.Find("BuyBtn"));
            }
            if (buyTowerBtn != null)
            {
                if (buyTowerIconImage == null)
                {
                    Transform iconTrans = buyTowerBtn.transform.Find("Icon");
                    if (iconTrans != null) buyTowerIconImage = iconTrans.GetComponent<Image>();
                }
                if (_defaultBuyIconSprite == null && buyTowerIconImage != null)
                {
                    _defaultBuyIconSprite = buyTowerIconImage.sprite;
                }
                if (buyTowerPriceText == null)
                {
                    Transform priceTrans = buyTowerBtn.transform.Find("Text (TMP)");
                    buyTowerPriceText = priceTrans != null ? priceTrans.GetComponent<TextMeshProUGUI>() : buyTowerBtn.GetComponentInChildren<TextMeshProUGUI>();
                }
                EnsureBuyTierInfoText();
                _buyCanvasGroup = buyTowerBtn.GetComponent<CanvasGroup>();
                if (_buyCanvasGroup == null)
                {
                    _buyCanvasGroup = buyTowerBtn.gameObject.AddComponent<CanvasGroup>();
                }
            }

            // 3. UpgradeBtn
            if (upgradeShieldBtn == null)
            {
                upgradeShieldBtn = GetOrAddButton(transform.Find("UpgradeBtn"));
            }
            if (upgradeShieldBtn != null)
            {
                if (upgradeIconImage == null)
                {
                    Transform iconTrans = upgradeShieldBtn.transform.Find("Icon");
                    if (iconTrans != null) upgradeIconImage = iconTrans.GetComponent<Image>();
                }
                if (_defaultUpgradeIconSprite == null && upgradeIconImage != null)
                {
                    _defaultUpgradeIconSprite = upgradeIconImage.sprite;
                }
                if (upgradeShieldPriceText == null)
                {
                    Transform priceTrans = upgradeShieldBtn.transform.Find("Text (TMP)");
                    upgradeShieldPriceText = priceTrans != null ? priceTrans.GetComponent<TextMeshProUGUI>() : upgradeShieldBtn.GetComponentInChildren<TextMeshProUGUI>();
                }
                EnsureUpgradeLevelInfoText();
                _upgradeCanvasGroup = upgradeShieldBtn.GetComponent<CanvasGroup>();
                if (_upgradeCanvasGroup == null)
                {
                    _upgradeCanvasGroup = upgradeShieldBtn.gameObject.AddComponent<CanvasGroup>();
                }
            }

            // 4. TrashBtn
            if (trashBtn == null)
            {
                trashBtn = GetOrAddButton(transform.Find("TrashBtn"));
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

            // ShoppingWindow üzerine ShoppingWindowController bileşeni ekle
            if (shoppingWindow != null && shoppingWindow.GetComponent<ShoppingWindowController>() == null)
            {
                shoppingWindow.AddComponent<ShoppingWindowController>();
            }
        }

        /// <summary>
        /// Butonların alt objelerinin (Icon, Badge, Text) parent objeye göre oranlanmış güvenli iç yüzey
        /// anchor değerlerini (offsetMin=0, offsetMax=0, sizeDelta=0) uygular.
        /// Görsellerin parent sınırlarının dışına taşmasını engeller.
        /// </summary>
        public void AdjustChildAnchorsAndAspect()
        {
            // 1. ShopBtn -> Icon (Tekil İkon: X: 0.25 - 0.75, Y: 0.33 - 0.77)
            if (shopBtn != null)
            {
                EnsureRectMask(shopBtn);
                Transform icon = shopBtn.transform.Find("Icon");
                if (icon != null)
                {
                    RectTransform rt = icon.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.25f, 0.33f);
                        rt.anchorMax = new Vector2(0.75f, 0.77f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = Vector2.zero;
                        rt.sizeDelta = Vector2.zero;
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                    }
                    Image img = icon.GetComponent<Image>();
                    if (img != null) img.preserveAspect = true;
                }
            }

            // 2. BuyBtn -> Icon (Badge) & Text (TMP) (İkili Eleman: İkon X: 0.13 - 0.40, Text X: 0.42 - 0.85)
            if (buyTowerBtn != null)
            {
                EnsureRectMask(buyTowerBtn);
                Transform icon = buyTowerBtn.transform.Find("Icon");
                if (icon != null)
                {
                    RectTransform rt = icon.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.13f, 0.33f);
                        rt.anchorMax = new Vector2(0.40f, 0.83f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = Vector2.zero;
                        rt.sizeDelta = Vector2.zero;
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                    }
                    Image img = icon.GetComponent<Image>();
                    if (img != null) img.preserveAspect = true;

                    // Badge (Kalkan Rozeti: İkonun sağ-alt çeyreğinde X: 0.60 - 0.90, Y: 0.20 - 0.70)
                    Transform badgeTrans = icon.Find("Badge");
                    if (badgeTrans != null)
                    {
                        RectTransform badgeRt = badgeTrans.GetComponent<RectTransform>();
                        if (badgeRt != null)
                        {
                            badgeRt.anchorMin = new Vector2(0.60f, 0.20f);
                            badgeRt.anchorMax = new Vector2(0.90f, 0.70f);
                            badgeRt.pivot = new Vector2(0.5f, 0.5f);
                            badgeRt.anchoredPosition = Vector2.zero;
                            badgeRt.sizeDelta = Vector2.zero;
                            badgeRt.offsetMin = Vector2.zero;
                            badgeRt.offsetMax = Vector2.zero;
                        }
                        Image badgeImg = badgeTrans.GetComponent<Image>();
                        if (badgeImg != null) badgeImg.preserveAspect = true;
                    }
                }

                Transform textTrans = buyTowerBtn.transform.Find("Text (TMP)");
                if (textTrans != null)
                {
                    RectTransform textRt = textTrans.GetComponent<RectTransform>();
                    if (textRt != null)
                    {
                        textRt.anchorMin = new Vector2(0.42f, 0.35f);
                        textRt.anchorMax = new Vector2(0.85f, 0.80f);
                        textRt.pivot = new Vector2(0.5f, 0.5f);
                        textRt.anchoredPosition = Vector2.zero;
                        textRt.sizeDelta = Vector2.zero;
                        textRt.offsetMin = Vector2.zero;
                        textRt.offsetMax = Vector2.zero;
                    }
                    TextMeshProUGUI tmp = textTrans.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.enableAutoSizing = true;
                        tmp.fontSizeMin = 20;
                        tmp.fontSizeMax = 44;
                        tmp.alignment = TextAlignmentOptions.Center;
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                        tmp.overflowMode = TextOverflowModes.Ellipsis;
                    }
                }
            }

            // 3. UpgradeBtn -> Icon & Text (TMP) (İkili Eleman: İkon X: 0.13 - 0.40, Text X: 0.42 - 0.85)
            if (upgradeShieldBtn != null)
            {
                EnsureRectMask(upgradeShieldBtn);
                Transform icon = upgradeShieldBtn.transform.Find("Icon");
                if (icon != null)
                {
                    RectTransform rt = icon.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.13f, 0.33f);
                        rt.anchorMax = new Vector2(0.40f, 0.83f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = Vector2.zero;
                        rt.sizeDelta = Vector2.zero;
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                    }
                    Image img = icon.GetComponent<Image>();
                    if (img != null) img.preserveAspect = true;
                }

                Transform textTrans = upgradeShieldBtn.transform.Find("Text (TMP)");
                if (textTrans != null)
                {
                    RectTransform textRt = textTrans.GetComponent<RectTransform>();
                    if (textRt != null)
                    {
                        textRt.anchorMin = new Vector2(0.42f, 0.35f);
                        textRt.anchorMax = new Vector2(0.85f, 0.80f);
                        textRt.pivot = new Vector2(0.5f, 0.5f);
                        textRt.anchoredPosition = Vector2.zero;
                        textRt.sizeDelta = Vector2.zero;
                        textRt.offsetMin = Vector2.zero;
                        textRt.offsetMax = Vector2.zero;
                    }
                    TextMeshProUGUI tmp = textTrans.GetComponent<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.enableAutoSizing = true;
                        tmp.fontSizeMin = 20;
                        tmp.fontSizeMax = 44;
                        tmp.alignment = TextAlignmentOptions.Center;
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                        tmp.overflowMode = TextOverflowModes.Ellipsis;
                    }
                }
            }

            // 4. TrashBtn -> Icon (Tekil İkon: X: 0.25 - 0.75, Y: 0.33 - 0.80)
            if (trashBtn != null)
            {
                EnsureRectMask(trashBtn);
                Transform icon = trashBtn.transform.Find("Icon");
                if (icon != null)
                {
                    RectTransform rt = icon.GetComponent<RectTransform>();
                    if (rt != null)
                    {
                        rt.anchorMin = new Vector2(0.25f, 0.33f);
                        rt.anchorMax = new Vector2(0.75f, 0.80f);
                        rt.pivot = new Vector2(0.5f, 0.5f);
                        rt.anchoredPosition = Vector2.zero;
                        rt.sizeDelta = Vector2.zero;
                        rt.offsetMin = Vector2.zero;
                        rt.offsetMax = Vector2.zero;
                    }
                    Image img = icon.GetComponent<Image>();
                    if (img != null) img.preserveAspect = true;
                }
            }
        }

        private void EnsureRectMask(Button btn)
        {
            if (btn == null) return;
            RectMask2D mask = btn.GetComponent<RectMask2D>();
            if (mask == null)
            {
                btn.gameObject.AddComponent<RectMask2D>();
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

                var buyForwarder = buyTowerBtn.GetComponent<DisabledButtonClickForwarder>();
                if (buyForwarder == null)
                {
                    buyForwarder = buyTowerBtn.gameObject.AddComponent<DisabledButtonClickForwarder>();
                }
                buyForwarder.Initialize(buyTowerBtn, HandleDisabledBuyClicked);
            }

            if (upgradeShieldBtn != null)
            {
                upgradeShieldBtn.onClick.RemoveListener(UpgradeShieldDefense);
                upgradeShieldBtn.onClick.AddListener(UpgradeShieldDefense);

                var upForwarder = upgradeShieldBtn.GetComponent<DisabledButtonClickForwarder>();
                if (upForwarder == null)
                {
                    upForwarder = upgradeShieldBtn.gameObject.AddComponent<DisabledButtonClickForwarder>();
                }
                upForwarder.Initialize(upgradeShieldBtn, HandleDisabledUpgradeClicked);
            }

            if (trashBtn != null)
            {
                trashBtn.onClick.RemoveListener(OnTrashButtonClicked);
                trashBtn.onClick.AddListener(OnTrashButtonClicked);
            }

            // ShoppingWindow altındaki Close butonlarına otomatik kapatma dinleyicisi bağla
            if (shoppingWindow != null)
            {
                Button[] allBtns = shoppingWindow.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < allBtns.Length; i++)
                {
                    Button b = allBtns[i];
                    if (b != null && (b.name.IndexOf("close", StringComparison.OrdinalIgnoreCase) >= 0 || allBtns.Length == 1))
                    {
                        b.onClick.RemoveListener(CloseShop);
                        b.onClick.AddListener(CloseShop);
                    }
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
            RefreshAllActionStates();
        }

        /// <summary>
        /// BuyBtn ve UpgradeBtn görsel/aktiflik durumlarını tek noktadan günceller.
        /// </summary>
        public void RefreshAllActionStates()
        {
            UpdateBuyButtonState();
            UpdateUpgradeButtonInteractable();
        }

        private void EnsureBuyTierInfoText()
        {
            if (buyTowerBtn == null || buyTierInfoText != null) return;

            Transform existing = buyTowerBtn.transform.Find("BuyTierInfo");
            if (existing != null)
            {
                buyTierInfoText = existing.GetComponent<TextMeshProUGUI>();
                return;
            }

            if (buyTowerBtn.transform.Find("Text (TMP)") == null) return;

            GameObject infoObj = new GameObject("BuyTierInfo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            infoObj.transform.SetParent(buyTowerBtn.transform, false);

            RectTransform rt = infoObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.16f);
            rt.anchorMax = new Vector2(0.92f, 0.35f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = infoObj.GetComponent<TextMeshProUGUI>();
            if (buyTowerPriceText != null && buyTowerPriceText.font != null)
            {
                tmp.font = buyTowerPriceText.font;
            }
            tmp.text = "Tier 1";
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.95f, 0.92f, 1f, 0.95f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;

            buyTierInfoText = tmp;
        }

        /// <summary>
        /// BuyBtn üzerindeki kule ikonu, maliyet yazısı, Tier etiketi, renk ve aktiflik durumunu günceller.
        /// </summary>
        public void UpdateBuyButtonState()
        {
            int price = towerPrice;
            TowerDataSO offer = null;

            if (GameManager.Instance != null)
            {
                offer = GameManager.Instance.CurrentBuyOffer;
                if (offer == null)
                {
                    offer = GameManager.Instance.RollNextBuyOffer(allowSameAsCurrent: true);
                }
                if (offer != null && offer.Data != null)
                {
                    price = GameManager.Instance.CurrentBuyOfferPrice;
                }
            }

            // Kule görselini güncelle
            if (buyTowerIconImage != null)
            {
                Sprite targetSprite = offer != null ? offer.Icon : null;
                if (targetSprite == null && offer != null && offer.TowerPrefab != null)
                {
                    Image prefabImg = offer.TowerPrefab.GetComponent<Image>();
                    if (prefabImg != null) targetSprite = prefabImg.sprite;
                }

                if (targetSprite != null)
                {
                    buyTowerIconImage.sprite = targetSprite;
                }
                else if (_defaultBuyIconSprite != null && buyTowerIconImage.sprite == null)
                {
                    buyTowerIconImage.sprite = _defaultBuyIconSprite;
                }
            }

            bool hasEmptySlot = GameManager.Instance == null || GameManager.Instance.GetEmptyGridSlot() != null;
            bool hasEnoughGold = CurrencyManager.Instance == null || CurrencyManager.Instance.HasEnoughGold(price);
            bool validOffer = GameManager.Instance == null || (offer != null && offer.Data != null && GameManager.Instance.ResolveTowerPrefabForSO(offer) != null);
            bool canPurchase = validOffer && hasEmptySlot && hasEnoughGold;

            if (!validOffer)
            {
                _lastBuyFailReason = "Geçerli kule verisi bulunamadı.";
            }
            else if (!hasEmptySlot)
            {
                _lastBuyFailReason = "Boş slot olmadığı için kule oluşturamazsınız.";
            }
            else if (!hasEnoughGold)
            {
                _lastBuyFailReason = $"Yetersiz Altın! (Gereken: {price})";
            }
            else
            {
                _lastBuyFailReason = string.Empty;
            }

            if (buyTowerPriceText != null)
            {
                if (!hasEmptySlot)
                {
                    buyTowerPriceText.text = "DOLU";
                    buyTowerPriceText.color = unaffordableTextColor;
                }
                else
                {
                    buyTowerPriceText.text = price.ToString("N0");
                    buyTowerPriceText.color = hasEnoughGold ? affordableTextColor : unaffordableTextColor;
                }
            }

            if (buyTierInfoText != null)
            {
                int offerTier = (offer != null && offer.Data != null) ? offer.Data.Tier : 1;
                if (!hasEmptySlot)
                {
                    buyTierInfoText.text = $"Tier {offerTier} (Slot Yok)";
                    buyTierInfoText.color = new Color(1f, 0.72f, 0.72f, 1f);
                }
                else
                {
                    buyTierInfoText.text = $"Tier {offerTier}";
                    buyTierInfoText.color = hasEnoughGold ? new Color(1f, 0.96f, 0.85f, 1f) : new Color(1f, 0.72f, 0.72f, 1f);
                }
            }

            if (buyTowerBtn != null)
            {
                buyTowerBtn.interactable = canPurchase;
            }

            if (_buyCanvasGroup != null)
            {
                _buyCanvasGroup.alpha = canPurchase ? 1f : disabledButtonAlpha;
            }
        }

        private void HandleDisabledBuyClicked()
        {
            if (IsGameplayPaused()) return;
            UpdateBuyButtonState();
            TriggerShakeAnimation(buyTowerBtn);
            if (!string.IsNullOrEmpty(_lastBuyFailReason))
            {
                ShowWarningMessage(_lastBuyFailReason);
            }
        }

        private void HandleDisabledUpgradeClicked()
        {
            if (IsGameplayPaused()) return;
            UpdateUpgradeButtonInteractable();
            TriggerShakeAnimation(upgradeShieldBtn);
            if (!string.IsNullOrEmpty(_lastUpgradeFailReason))
            {
                ShowWarningMessage(_lastUpgradeFailReason);
            }
        }

        #region 1. Dükkan (ShoppingWindow) – Oyun Akışının Kontrolü
        /// <summary>
        /// Mağaza ekranını açar ve oyun akışını (Game Flow) durdurur.
        /// </summary>
        public void OpenShop()
        {
            AnimateButtonClick(shopBtn);

            // 1. Oyun akışını durdur
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PauseGame();
            }
            else
            {
                Time.timeScale = 0f;
            }

            // 2. Pencereyi aç
            if (shoppingWindow != null)
            {
                shoppingWindow.SetActive(true);
                OnShopOpened?.Invoke();
                Debug.Log($"[{nameof(ActionAreaController)}] Mağaza (ShoppingWindow) açıldı -> Oyun akışı durduruldu.");
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenScreen(ScreenType.Shop);
                OnShopOpened?.Invoke();
                Debug.Log($"[{nameof(ActionAreaController)}] UIManager üzerinden Mağaza açıldı -> Oyun akışı durduruldu.");
            }
            else
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] ShoppingWindow nesnesi bulunamadı!");
            }
        }

        /// <summary>
        /// Mağaza ekranını kapatır ve oyun akışının durdurulduğu noktadan devam etmesini sağlar.
        /// </summary>
        public void CloseShop()
        {
            // 1. Pencereyi kapat
            if (shoppingWindow != null)
            {
                shoppingWindow.SetActive(false);
                Debug.Log($"[{nameof(ActionAreaController)}] Mağaza (ShoppingWindow) kapatıldı.");
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.CloseScreen(ScreenType.Shop);
            }

            // 2. Oyun akışını kaldığı yerden devam ettir (başka bir engelleyici UI ekranı açık değilse)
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

            OnShopClosed?.Invoke();
        }
        #endregion

        private static bool IsGameplayPaused()
        {
            return (GameManager.Instance != null && GameManager.Instance.IsGamePaused) || Time.timeScale <= 0f;
        }

        #region 2. BuyBtn – Kule Oluşturma İşlevi
        /// <summary>
        /// Butona basıldığında yeni bir kule oluşturur ve sahnedeki uygun boş slota yerleştirir.
        /// Sahnede boş slot bulunmuyorsa işlem yapılmaz ve "Boş slot olmadığı için kule oluşturamazınız." uyarısı gösterilir.
        /// </summary>
        public void BuyTower()
        {
            if (IsGameplayPaused() || _isProcessingBuyClick) return;

            _isProcessingBuyClick = true;
            try
            {
                if (GameManager.Instance == null)
                {
                    Debug.LogWarning($"[{nameof(ActionAreaController)}] GameManager bulunamadı!");
                    return;
                }

                if (GameManager.Instance.TryPurchaseCurrentOffer(out Tower newTower, out string failReason))
                {
                    AnimateButtonClick(buyTowerBtn);
                    OnTowerPurchased?.Invoke(newTower);
                    Debug.Log($"[{nameof(ActionAreaController)}] Yeni kule satın alındı: {newTower.name}");
                }
                else
                {
                    if (!string.IsNullOrEmpty(failReason))
                    {
                        ShowWarningMessage(failReason);
                    }
                    TriggerShakeAnimation(buyTowerBtn);
                }

                RefreshAllActionStates();
            }
            finally
            {
                _isProcessingBuyClick = false;
            }
        }

        /// <summary>
        /// Ekrandaki uyarı / bilgi toast panelini ve bekleyen animasyonunu anında kapatır.
        /// </summary>
        public void HideWarningMessageImmediate()
        {
            if (_toastCoroutine != null)
            {
                StopCoroutine(_toastCoroutine);
                _toastCoroutine = null;
            }

            if (warningToastPanel == null || warningToastText == null)
            {
                SetupToastPanel();
            }

            if (warningToastText != null)
            {
                warningToastText.text = string.Empty;
            }

            if (warningToastPanel != null)
            {
                CanvasGroup cg = warningToastPanel.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 0f;
                warningToastPanel.SetActive(false);
            }

            // Sahne içinde kalmış tüm ToastWarningPanel örneklerini kapat
            Canvas[] allCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int c = 0; c < allCanvases.Length; c++)
            {
                if (allCanvases[c] == null) continue;
                Transform[] children = allCanvases[c].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < children.Length; i++)
                {
                    if (children[i] != null && children[i].name == "ToastWarningPanel")
                    {
                        CanvasGroup childCg = children[i].GetComponent<CanvasGroup>();
                        if (childCg != null) childCg.alpha = 0f;
                        children[i].gameObject.SetActive(false);
                    }
                }
            }
        }

        /// <summary>
        /// Kullanıcıya ekran üzerinde toast uyarısı ve konsolda log gösterir.
        /// </summary>
        public void ShowWarningMessage(string message)
        {
            Debug.LogWarning(message);
            OnWarningOccurred?.Invoke(message);

            if (_toastCoroutine != null)
            {
                StopCoroutine(_toastCoroutine);
                _toastCoroutine = null;
            }
            if (gameObject.activeInHierarchy)
            {
                _toastCoroutine = StartCoroutine(ToastMessageRoutine(message));
            }
        }

        private IEnumerator ToastMessageRoutine(string message)
        {
            if (warningToastPanel == null || warningToastText == null)
            {
                SetupToastPanel();
            }

            if (warningToastText != null)
            {
                warningToastText.text = message;
            }

            if (warningToastPanel != null)
            {
                warningToastPanel.SetActive(true);
                warningToastPanel.transform.SetAsLastSibling();

                CanvasGroup cg = warningToastPanel.GetComponent<CanvasGroup>();
                if (cg == null) cg = warningToastPanel.AddComponent<CanvasGroup>();

                // Fade In (0.15s)
                float elapsed = 0f;
                float duration = 0.15f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    cg.alpha = Mathf.Clamp01(elapsed / duration);
                    yield return null;
                }
                cg.alpha = 1f;

                // Ekranda kalma süresi (2.0s)
                yield return new WaitForSecondsRealtime(2.0f);

                // Fade Out (0.25s)
                elapsed = 0f;
                duration = 0.25f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    cg.alpha = Mathf.Clamp01(1f - (elapsed / duration));
                    yield return null;
                }
                cg.alpha = 0f;
                warningToastPanel.SetActive(false);
            }

            _toastCoroutine = null;
        }

        private void SetupToastPanel()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = FindAnyObjectByType<Canvas>();
            }
            if (canvas == null) return;

            Transform existing = canvas.transform.Find("ToastWarningPanel");
            if (existing != null)
            {
                warningToastPanel = existing.gameObject;
                warningToastText = warningToastPanel.GetComponentInChildren<TextMeshProUGUI>();
                Image existingBg = warningToastPanel.GetComponent<Image>();
                if (existingBg != null) existingBg.raycastTarget = false;
                if (warningToastText != null) warningToastText.raycastTarget = false;
                CanvasGroup existingCg = warningToastPanel.GetComponent<CanvasGroup>();
                if (existingCg != null)
                {
                    existingCg.blocksRaycasts = false;
                    existingCg.interactable = false;
                }
                return;
            }

            GameObject panelObj = new GameObject("ToastWarningPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
            panelObj.transform.SetParent(canvas.transform, false);

            RectTransform rt = panelObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.15f, 0.45f);
            rt.anchorMax = new Vector2(0.85f, 0.55f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image bg = panelObj.GetComponent<Image>();
            bg.color = new Color(0.12f, 0.12f, 0.15f, 0.92f);
            bg.raycastTarget = false;

            CanvasGroup panelCg = panelObj.GetComponent<CanvasGroup>();
            if (panelCg != null)
            {
                panelCg.blocksRaycasts = false;
                panelCg.interactable = false;
            }

            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObj.transform.SetParent(panelObj.transform, false);

            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(20f, 10f);
            textRt.offsetMax = new Vector2(-20f, -10f);

            TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
            tmp.text = "";
            tmp.fontSize = 28f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.85f, 0.3f, 1f);
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;

            warningToastPanel = panelObj;
            warningToastText = tmp;
            warningToastPanel.SetActive(false);
        }
        #endregion

        #region 3. UpgradeBtn – Kule Yükseltme İşlevi
        private void EnsureUpgradeLevelInfoText()
        {
            if (upgradeShieldBtn == null || upgradeLevelInfoText != null) return;

            Transform existing = upgradeShieldBtn.transform.Find("UpgradeLevelInfo");
            if (existing != null)
            {
                upgradeLevelInfoText = existing.GetComponent<TextMeshProUGUI>();
                return;
            }

            // Sadece butonun sahnede gerçek metin/ikon yapısı varsa alt bilgi etiketi oluştur
            if (upgradeShieldBtn.transform.Find("Text (TMP)") == null) return;

            GameObject infoObj = new GameObject("UpgradeLevelInfo", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            infoObj.transform.SetParent(upgradeShieldBtn.transform, false);

            RectTransform rt = infoObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.08f, 0.16f);
            rt.anchorMax = new Vector2(0.92f, 0.35f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = infoObj.GetComponent<TextMeshProUGUI>();
            if (upgradeShieldPriceText != null && upgradeShieldPriceText.font != null)
            {
                tmp.font = upgradeShieldPriceText.font;
            }
            tmp.text = "Kule Seç";
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 12f;
            tmp.fontSizeMax = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.92f, 0.96f, 1f, 0.95f);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.raycastTarget = false;

            upgradeLevelInfoText = tmp;
        }

        /// <summary>
        /// UpgradeBtn'in aktiflik, maliyet yazısı, seviye geçiş etiketi ve görsel durumunu seçili kule ve altın bakiyesine göre günceller.
        /// </summary>
        public void UpdateUpgradeButtonInteractable()
        {
            if (SelectedTower == null)
            {
                _lastUpgradeFailReason = "Önce yükseltmek için bir kule seçin.";

                if (upgradeIconImage != null && _defaultUpgradeIconSprite != null)
                {
                    upgradeIconImage.sprite = _defaultUpgradeIconSprite;
                }

                if (upgradeShieldPriceText != null)
                {
                    upgradeShieldPriceText.text = "SEÇ";
                    upgradeShieldPriceText.color = affordableTextColor;
                }

                if (upgradeLevelInfoText != null)
                {
                    upgradeLevelInfoText.text = "Kule Seç";
                    upgradeLevelInfoText.color = new Color(0.9f, 0.95f, 1f, 0.9f);
                }

                if (upgradeShieldBtn != null)
                {
                    upgradeShieldBtn.interactable = false;
                }

                if (_upgradeCanvasGroup != null)
                {
                    _upgradeCanvasGroup.alpha = disabledButtonAlpha;
                }
                return;
            }

            if (upgradeIconImage != null)
            {
                Sprite towerSprite = SelectedTower.Data != null ? SelectedTower.Data.Icon : null;
                if (towerSprite == null)
                {
                    Image towerImg = SelectedTower.GetComponent<Image>();
                    if (towerImg != null) towerSprite = towerImg.sprite;
                }
                upgradeIconImage.sprite = towerSprite != null ? towerSprite : _defaultUpgradeIconSprite;
            }

            int tier = SelectedTower.Data != null ? SelectedTower.Data.Tier : 1;
            int curLvl = SelectedTower.UpgradeLevel;
            int maxLvl = SelectedTower.MaxUpgradeLevel;

            bool isDead = SelectedTower.HealthController != null && SelectedTower.HealthController.IsDead;
            if (isDead)
            {
                _lastUpgradeFailReason = "İmha olmuş kule yükseltilemez.";
                if (upgradeLevelInfoText != null) upgradeLevelInfoText.text = "İMHA";
                if (upgradeShieldBtn != null) upgradeShieldBtn.interactable = false;
                if (_upgradeCanvasGroup != null) _upgradeCanvasGroup.alpha = disabledButtonAlpha;
                return;
            }

            bool isMax = SelectedTower.IsMaxUpgradeLevel || !SelectedTower.CanUpgrade;
            if (isMax)
            {
                _lastUpgradeFailReason = "Seçili kule zaten maksimum seviyede!";

                if (upgradeShieldPriceText != null)
                {
                    upgradeShieldPriceText.text = "MAX";
                    upgradeShieldPriceText.color = maxLevelTextColor;
                }

                if (upgradeLevelInfoText != null)
                {
                    upgradeLevelInfoText.text = $"T{tier}  Lv.{curLvl}/{maxLvl}";
                    upgradeLevelInfoText.color = maxLevelTextColor;
                }

                if (upgradeShieldBtn != null)
                {
                    upgradeShieldBtn.interactable = false;
                }

                if (_upgradeCanvasGroup != null)
                {
                    _upgradeCanvasGroup.alpha = 0.72f;
                }
                return;
            }

            int cost = SelectedTower.NextUpgradeCost;
            if (cost <= 0 && SelectedTower.UpgradeController == null)
            {
                cost = shieldPrice;
            }

            bool hasEnoughGold = CurrencyManager.Instance != null && CurrencyManager.Instance.HasEnoughGold(cost);
            _lastUpgradeFailReason = CurrencyManager.Instance == null
                ? "Ekonomi sistemi hazır değil; yükseltme yapılamadı."
                : (hasEnoughGold ? string.Empty : $"Yetersiz Altın! (Gereken: {cost})");

            if (upgradeShieldPriceText != null)
            {
                upgradeShieldPriceText.text = cost.ToString("N0");
                upgradeShieldPriceText.color = hasEnoughGold ? affordableTextColor : unaffordableTextColor;
            }

            if (upgradeLevelInfoText != null)
            {
                upgradeLevelInfoText.text = $"T{tier}  Lv.{curLvl} -> {curLvl + 1}";
                upgradeLevelInfoText.color = hasEnoughGold ? new Color(0.85f, 1f, 0.85f, 1f) : unaffordableTextColor;
            }

            if (upgradeShieldBtn != null)
            {
                upgradeShieldBtn.interactable = hasEnoughGold;
            }

            if (_upgradeCanvasGroup != null)
            {
                _upgradeCanvasGroup.alpha = hasEnoughGold ? 1f : disabledButtonAlpha;
            }
        }

        /// <summary>
        /// Seçili kuleyi TowerUpgradeController üzerinden (Kalkan/Can + Saldırı + Menzil) bir üst seviyeye yükseltir.
        /// Tüm koşulları yeniden doğrular ve çift tıklama koruması uygular.
        /// </summary>
        public void UpgradeSelectedTower()
        {
            UpgradeShieldDefense();
        }

        /// <summary>
        /// Geriye dönük uyumluluk için mevcut isim korunur; seçili kulenin tüm upgrade (Kalkan/Can + Saldırı + Menzil) akışını çalıştırır.
        /// </summary>
        public void UpgradeShieldDefense()
        {
            if (IsGameplayPaused() || _isProcessingUpgradeClick) return;

            _isProcessingUpgradeClick = true;
            try
            {
                if (SelectedTower == null)
                {
                    string msg = "Önce yükseltmek için bir kule seçin.";
                    ShowWarningMessage(msg);
                    TriggerShakeAnimation(upgradeShieldBtn);
                    UpdateUpgradeButtonInteractable();
                    return;
                }

                Tower targetTower = SelectedTower;
                if (targetTower.UpgradeController != null)
                {
                    if (targetTower.UpgradeController.TryPurchaseUpgrade(out string failReason))
                    {
                        HideWarningMessageImmediate();
                        AnimateButtonClick(upgradeShieldBtn);
                        OnShieldUpgraded?.Invoke(shieldHealthBonus);
                        OnTowerShieldUpgraded?.Invoke(targetTower, targetTower.ShieldLevel);
                        Debug.Log($"[{nameof(ActionAreaController)}] {targetTower.name} yükseltildi! Yeni Upgrade Lv.{targetTower.UpgradeLevel}/{targetTower.MaxUpgradeLevel}, Kalkan: {targetTower.ShieldLevel}/{targetTower.MaxShieldLevel}");
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(failReason))
                        {
                            ShowWarningMessage(failReason);
                        }
                        TriggerShakeAnimation(upgradeShieldBtn);
                    }
                }
                else
                {
                    if (targetTower.IsMaxShieldLevel)
                    {
                        ShowWarningMessage("Seçili kule zaten maksimum seviyede!");
                        TriggerShakeAnimation(upgradeShieldBtn);
                        UpdateUpgradeButtonInteractable();
                        return;
                    }

                    if (CurrencyManager.Instance == null)
                    {
                        ShowWarningMessage("Ekonomi sistemi hazır değil; yükseltme yapılamadı.");
                        TriggerShakeAnimation(upgradeShieldBtn);
                        UpdateUpgradeButtonInteractable();
                        return;
                    }

                    if (!CurrencyManager.Instance.HasEnoughGold(shieldPrice) || !CurrencyManager.Instance.SpendGold(shieldPrice, true))
                    {
                        ShowWarningMessage($"Yetersiz Altın! (Gereken: {shieldPrice})");
                        TriggerShakeAnimation(upgradeShieldBtn);
                        UpdateUpgradeButtonInteractable();
                        return;
                    }

                    if (targetTower.UpgradeShield(shieldHealthBonus))
                    {
                        HideWarningMessageImmediate();
                        AnimateButtonClick(upgradeShieldBtn);
                        OnShieldUpgraded?.Invoke(shieldHealthBonus);
                        OnTowerShieldUpgraded?.Invoke(targetTower, targetTower.ShieldLevel);
                    }
                    else
                    {
                        CurrencyManager.Instance.AddGold(shieldPrice, true);
                    }
                }

                RefreshAllActionStates();
            }
            finally
            {
                _isProcessingUpgradeClick = false;
            }
        }

        /// <summary>
        /// Belirtilen kuleyi seçer.
        /// </summary>
        public void SelectTower(Tower tower)
        {
            if (IsGameplayPaused()) return;

            if (tower != null)
            {
                tower.Select();
            }
            else
            {
                DeselectTower();
            }
        }

        /// <summary>
        /// Kule seçimini kaldırır.
        /// </summary>
        public void DeselectTower()
        {
            Tower.DeselectAll();
        }
        #endregion

        #region 4. Çöp Kutusu & Geri Dönüşüm (Recycle / Trash) İşlemleri
        /// <summary>
        /// Çöp kutusu butonuna tıklandığında grid üzerindeki en düşük seviyeli gereksiz bir kuleyi silip altın iadesi yapar.
        /// </summary>
        public void OnTrashButtonClicked()
        {
            if (IsGameplayPaused()) return;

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
            if (IsGameplayPaused()) return;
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
            if (IsGameplayPaused()) return false;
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

            if (SelectedTower == tower)
            {
                DeselectTower();
            }

            int refund = GameManager.Instance != null
                ? GameManager.Instance.GetTowerRecycleRefund(tower)
                : (tower.Data != null && tower.Data.Tier > 1 ? recycleRefundAmount * tower.Data.Tier : recycleRefundAmount);

            // Altın iadesi ekle
            if (CurrencyManager.Instance != null)
            {
                CurrencyManager.Instance.AddGold(refund, true);
            }

            // Kuleyi slottan hemen ayır ve kapat (aynı frame içinde BuyBtn boş slotu anında algılasın)
            if (tower.MovementController != null)
            {
                tower.MovementController.StopSnapAnimation();
            }

            OnTowerRecycled?.Invoke(tower, refund);
            Debug.Log($"[{nameof(ActionAreaController)}] Kule geri dönüştürüldü ({tower.name}, Tier {tower.Data?.Tier}) -> +{refund} Altın iade edildi!");

            GameManager.Instance?.GameFactory?.RemoveTower(tower);
            tower.transform.SetParent(null);
            tower.gameObject.SetActive(false);
            GameManager.Instance?.NotifyBoardSlotsChanged();

            GameManager.SafeDestroy(tower.gameObject);
            AnimateButtonClick(trashBtn);
            RefreshAllActionStates();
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
            if (btn == null || !gameObject.activeInHierarchy || !btn.gameObject.activeInHierarchy) return;
            StartCoroutine(PunchScaleRoutine(btn.transform));
        }

        private void TriggerShakeAnimation(Button btn)
        {
            if (btn == null || !gameObject.activeInHierarchy || !btn.gameObject.activeInHierarchy) return;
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
