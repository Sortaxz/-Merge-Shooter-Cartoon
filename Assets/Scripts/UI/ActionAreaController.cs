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

        [Header("5. Uyarı & Bildirim (Toast Banner UI)")]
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
            AdjustChildAnchorsAndAspect();
        }

        private void OnEnable()
        {
            Tower.OnTowerSelected += HandleTowerSelected;
            Tower.OnTowerDeselected += HandleTowerDeselected;
            UpdateUpgradeButtonInteractable();
        }

        private void Start()
        {
            WireButtons();
            UpdatePriceLabels();
            UpdateUpgradeButtonInteractable();
        }

        private void OnDisable()
        {
            Tower.OnTowerSelected -= HandleTowerSelected;
            Tower.OnTowerDeselected -= HandleTowerDeselected;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            UnwireButtons();
        }

        private void HandleTowerSelected(Tower tower)
        {
            UpdateUpgradeButtonInteractable();
        }

        private void HandleTowerDeselected(Tower tower)
        {
            UpdateUpgradeButtonInteractable();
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
            if (buyTowerPriceText != null)
            {
                buyTowerPriceText.text = towerPrice.ToString();
            }
            if (upgradeShieldPriceText != null)
            {
                upgradeShieldPriceText.text = shieldPrice.ToString();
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
            if (IsGameplayPaused()) return;

            AnimateButtonClick(buyTowerBtn);

            // GameManager kontrolü
            if (GameManager.Instance == null)
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] GameManager bulunamadı!");
                return;
            }

            // Sahnedeki uygun boş slotu tespit et
            Transform emptySlot = GameManager.Instance.GetEmptyGridSlot();
            if (emptySlot == null)
            {
                // Boş slot bulunamadığında kullanıcıya uyarı mesajı göster ve işlemi iptal et
                string emptySlotWarning = "Boş slot olmadığı için kule oluşturamazsınız.";
                ShowWarningMessage(emptySlotWarning);
                TriggerShakeAnimation(buyTowerBtn);
                return;
            }

            // Altın kontrolü (mevcutsa harcanır)
            if (CurrencyManager.Instance != null && CurrencyManager.Instance.HasEnoughGold(towerPrice))
            {
                CurrencyManager.Instance.SpendGold(towerPrice, true);
            }

            // Kuleyi boş slota oluştur
            Tower newTower = GameManager.Instance.CreateTowerOnEmptySlot();
            if (newTower != null)
            {
                OnTowerPurchased?.Invoke(newTower);
                Debug.Log($"[{nameof(ActionAreaController)}] Yeni kule başarıyla oluşturuldu: {newTower.name} -> Slot: {emptySlot.name}");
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
            }
            _toastCoroutine = StartCoroutine(ToastMessageRoutine(message));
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

            warningToastPanel = panelObj;
            warningToastText = tmp;
            warningToastPanel.SetActive(false);
        }
        #endregion

        #region 3. UpgradeBtn – Kule Yükseltme İşlevi
        /// <summary>
        /// Kule yükseltme butonunun Interactable durumunu kurala göre günceller:
        /// - Herhangi bir kule seçilmediğinde: false (disable)
        /// - Bir kule seçildiğinde: true (active)
        /// - Seçili kule maksimum kalkan seviyesine ulaştığında: false (disable)
        /// </summary>
        public void UpdateUpgradeButtonInteractable()
        {
            if (upgradeShieldBtn == null) return;

            if (SelectedTower == null)
            {
                // Kural: Herhangi bir kule seçilmediğinde UpgradeBtn butonunun Interactable özelliği false (disable) olmalıdır.
                upgradeShieldBtn.interactable = false;
            }
            else
            {
                // Kural: Bir kule seçildiğinde UpgradeBtn butonunun Interactable özelliği true olmalıdır.
                // Kural: Seçili kule maksimum kalkan seviyesine ulaştığında daha fazla yükseltme yapılmamalıdır.
                bool isMaxShield = SelectedTower.IsMaxShieldLevel;
                upgradeShieldBtn.interactable = !isMaxShield;
            }
        }

        /// <summary>
        /// Seçili kulenin kalkan seviyesini yükseltir.
        /// Kalkan yükseltme işlemi, kulenin tanımlanmış maksimum kalkan seviyesini aşmayacak şekilde gerçekleştirilir.
        /// </summary>
        public void UpgradeShieldDefense()
        {
            if (IsGameplayPaused()) return;

            AnimateButtonClick(upgradeShieldBtn);

            // 1. Kule seçilmiş mi?
            if (SelectedTower == null)
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] Kule yükseltilemedi: Hiçbir kule seçili değil!");
                UpdateUpgradeButtonInteractable();
                TriggerShakeAnimation(upgradeShieldBtn);
                return;
            }

            // 2. Maksimum kalkan seviyesine ulaşıldı mı?
            if (SelectedTower.IsMaxShieldLevel)
            {
                Debug.LogWarning($"[{nameof(ActionAreaController)}] Seçili kule ({SelectedTower.name}) zaten maksimum kalkan seviyesine ({SelectedTower.MaxShieldLevel}) ulaştı! Daha fazla yükseltme yapılamaz.");
                UpdateUpgradeButtonInteractable();
                TriggerShakeAnimation(upgradeShieldBtn);
                return;
            }

            // 3. Altın harcaması (varsa)
            if (CurrencyManager.Instance != null && CurrencyManager.Instance.HasEnoughGold(shieldPrice))
            {
                CurrencyManager.Instance.SpendGold(shieldPrice, true);
            }

            // 4. Kalkan seviyesini yükselt
            bool upgraded = SelectedTower.UpgradeShield(shieldHealthBonus);
            if (upgraded)
            {
                OnShieldUpgraded?.Invoke(shieldHealthBonus);
                OnTowerShieldUpgraded?.Invoke(SelectedTower, SelectedTower.ShieldLevel);
                Debug.Log($"[{nameof(ActionAreaController)}] Seçili kulenin ({SelectedTower.name}) kalkan seviyesi başarıyla yükseltildi: Lv.{SelectedTower.ShieldLevel}/{SelectedTower.MaxShieldLevel}");
            }

            // 5. Buton interactable durumunu yenile (maksimuma ulaştıysa disable olur)
            UpdateUpgradeButtonInteractable();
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
