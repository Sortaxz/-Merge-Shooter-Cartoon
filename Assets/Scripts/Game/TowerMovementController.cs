using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Merge-Shooter oyun mekaniğine uygun olarak kulelerin grid slotları arasında sürüklenip bırakılmasını (Drag & Drop),
    /// geçerli slota yerleşmesini, geçersiz alanda eski slota geri dönmesini (Snap-back)
    /// ve aynı seviyedeki başka bir kule üzerine bırakıldığında birleşmesini (Merge) yöneten bileşen.
    /// 
    /// - Çift grid desteği: MergeGrid ve ActiveTowersBG arasında serbest ve iki yönlü hareket
    /// - 120ms akıcı Ease-Out Coroutine ile slot merkezine kusursuz yapışma (Snapping)
    /// - Slot takası (Swap): Farklı seviyedeki kulelerin üzerine bırakıldığında karşılıklı slot değişimi
    /// - Toleranslı mesafe yakalama: Hem kule merkezi hem de imleç mesafesini kontrol ederek kaçırmayı önler
    /// - DragLayer entegrasyonu: Sürükleme anında tüm UI'ların en üstünde çizilme garantisi
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasGroup))]
    public class TowerMovementController : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler, IPointerClickHandler
    {
        [Header("Referanslar")]
        [SerializeField] private Tower tower;
        [Tooltip("Kulenin şu anda oturduğu grid slotu Transform referansı.")]
        [SerializeField] private Transform currentSlot;

        [Header("Sürükleme & Yapışma Ayarları")]
        [Tooltip("Slota yapışma toleransı (ekran pikseli cinsinden).")]
        [SerializeField] private float snapThreshold = 220f;
        [Tooltip("Slota kayma animasyon süresi (saniye).")]
        [SerializeField] private float snapDuration = 0.12f;

        #region Runtime State
        private bool _isDragging;
        private bool _isSnapping;
        private Vector3 _dragWorldOffset;
        private Transform _originalSlot;
        private Canvas _parentCanvas;
        private RectTransform _rectTransform;
        private CanvasGroup _canvasGroup;
        private Coroutine _snapCoroutine;
        #endregion

        #region Events
        /// <summary>
        /// Sürükleme başladığında tetiklenir: (Tower tower, Transform originSlot).
        /// </summary>
        public event Action<Tower, Transform> OnDragStarted;

        /// <summary>
        /// Sürükleme devam ederken tetiklenir: (Vector3 worldPosition).
        /// </summary>
        public event Action<Vector3> OnDragging;

        /// <summary>
        /// Kule yeni bir slota başarıyla yerleştiğinde tetiklenir: (Tower tower, Transform newSlot).
        /// </summary>
        public event Action<Tower, Transform> OnPlacedOnSlot;

        /// <summary>
        /// Kule aynı seviyedeki başka bir kule üzerine bırakılıp merge tetiklendiğinde tetiklenir: (Tower sourceTower, Tower targetTower).
        /// </summary>
        public event Action<Tower, Tower> OnMergeTriggered;

        /// <summary>
        /// Geçersiz yere bırakılıp eski slotuna geri döndüğünde tetiklenir.
        /// </summary>
        public event Action OnSnapBack;

        /// <summary>
        /// Sürükleme sırasında hedef slota/kuleye göre anlık Merge önizlemesi veya boşalacak koridor bilgisi yayınlar.
        /// </summary>
        public static event Action<Tower, Transform, Transform, GameManager.MergePreviewInfo?> OnDragPreviewUpdated;

        /// <summary>
        /// Sürükleme bittiğinde veya iptal edildiğinde tüm önizleme göstergelerinin temizlenmesini bildirir.
        /// </summary>
        public static event Action OnDragPreviewCleared;
        #endregion

        #region Properties
        public Tower Tower => tower;
        public Transform CurrentSlot => currentSlot;
        public bool IsDragging => _isDragging;
        public bool IsSnapping => _isSnapping;
        #endregion

        private RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = GetComponent<RectTransform>();
                }
                return _rectTransform;
            }
        }

        private CanvasGroup CanvasGroup
        {
            get
            {
                if (_canvasGroup == null)
                {
                    _canvasGroup = GetComponent<CanvasGroup>();
                    if (_canvasGroup == null)
                    {
                        _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                    }
                }
                return _canvasGroup;
            }
        }

        private void SetRaycastsBlocked(bool blocked)
        {
            try
            {
                var cg = CanvasGroup;
                if (cg != null)
                {
                    cg.blocksRaycasts = blocked;
                }
            }
            catch
            {
                // EditMode veya test ortamında CanvasGroup eksikse güvenli şekilde yut
            }
        }

        private void Awake()
        {
            if (tower == null)
            {
                tower = GetComponent<Tower>();
            }

            _rectTransform = GetComponent<RectTransform>();
            _parentCanvas = GetComponentInParent<Canvas>();

            // CanvasGroup referansını güvenle al
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
            {
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            // Standart boyut ve pivot ayarları
            if (_rectTransform != null)
            {
                _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _rectTransform.sizeDelta = new Vector2(150f, 150f);
            }
        }

        private static bool IsGameplayPaused()
        {
            return (GameManager.Instance != null && GameManager.Instance.IsGamePaused) || Time.timeScale <= 0f;
        }

        private void OnEnable()
        {
            GameManager.OnGamePauseToggled += HandleGamePauseToggled;
        }

        private void OnDisable()
        {
            GameManager.OnGamePauseToggled -= HandleGamePauseToggled;
            StopSnapAnimation();
            if (_isDragging)
            {
                _isDragging = false;
                OnDragPreviewCleared?.Invoke();
            }
            SetRaycastsBlocked(true);
        }

        private void HandleGamePauseToggled(bool isPaused)
        {
            if (isPaused && _isDragging)
            {
                CancelDragging();
            }
        }

        private void CancelDragging()
        {
            if (!_isDragging) return;
            _isDragging = false;
            SetRaycastsBlocked(true);

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;

            Transform fallbackSlot = _originalSlot != null ? _originalSlot : currentSlot;
            if (fallbackSlot != null)
            {
                SetCurrentSlot(fallbackSlot, animate: false, snapImmediate: true);
                OnSnapBack?.Invoke();
            }
            OnDragPreviewCleared?.Invoke();
        }

        #region EventSystems Drag & Drop
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsGameplayPaused()) return;

            // EventSystems raycast yakalamasını garantiye almak için
            StopSnapAnimation();

            // Kuleyi seç
            if (tower != null)
            {
                tower.Select();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (IsGameplayPaused()) return;

            if (!_isDragging && tower != null)
            {
                tower.Select();
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (IsGameplayPaused()) return;

            StartDragging(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (IsGameplayPaused())
            {
                CancelDragging();
                return;
            }
            if (!_isDragging) return;

            Camera cam = GetEventCamera(eventData);
            if (RectTransform != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(RectTransform, eventData.position, cam, out Vector3 worldPoint))
            {
                transform.position = worldPoint + _dragWorldOffset;
                OnDragging?.Invoke(transform.position);
                UpdateDragPreview(eventData.position);
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging) return;
            if (IsGameplayPaused())
            {
                CancelDragging();
                return;
            }
            EndDragging(eventData);
        }
        #endregion

        public void StartDragging(PointerEventData eventData = null)
        {
            if (IsGameplayPaused())
                return;

            if (tower != null && tower.HealthController != null && tower.HealthController.IsDead)
                return;

            StopSnapAnimation();

            _isDragging = true;
            _originalSlot = currentSlot;

            // Kule sürüklendiğinde seçim ve silüet outline efektini aktif et
            if (tower != null)
            {
                tower.Select();
            }

            // 1. Raycast'lerin sürüklenen kulenin arkasındaki slotlara ve kulelere ulaşabilmesi için
            SetRaycastsBlocked(false);

            // 2. Fiziksel collider'ı sürükleme anında geçici kapat
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            // 3. Viewport ve Mask kısıtlamasından kurtulmak için en üst DragLayer katmanına al
            Transform dragLayer = GetDragLayer();
            transform.SetParent(dragLayer, true);
            transform.SetAsLastSibling();

            // 4. Boyut ve ölçeğin bozulmasını engelle
            transform.localScale = Vector3.one;
            if (RectTransform != null)
            {
                RectTransform.sizeDelta = new Vector2(150f, 150f);
            }

            // 5. İşaretçi yakalama ofseti (kulenin tutulan yerinden kaymasını önler)
            Vector2 pointerPos = eventData != null ? eventData.position : (Vector2)Input.mousePosition;
            Camera cam = GetEventCamera(eventData);

            if (RectTransform != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(RectTransform, pointerPos, cam, out Vector3 worldPoint))
            {
                _dragWorldOffset = transform.position - worldPoint;
            }
            else
            {
                _dragWorldOffset = Vector3.zero;
            }

            OnDragStarted?.Invoke(tower, _originalSlot);
            UpdateDragPreview(pointerPos);
            Debug.Log($"[{nameof(TowerMovementController)}] {gameObject.name} sürüklendi. Başlangıç Slotu: {(_originalSlot != null ? _originalSlot.name : "Yok")}");
        }

        public void EndDragging(PointerEventData eventData = null)
        {
            if (!_isDragging) return;
            _isDragging = false;
            OnDragPreviewCleared?.Invoke();

            Vector2 pointerPos = eventData != null ? eventData.position : (Vector2)Input.mousePosition;

            // 0. Çöp Kutusu / Geri Dönüşüm (Trash) Alanına Bırakıldı mı?
            if (UI.ActionAreaController.Instance != null && UI.ActionAreaController.Instance.TryRecycleDroppedTower(pointerPos, tower))
            {
                return;
            }

            // 1. En uygun hedef slotu tespit et (yalnızca geçerli, aktif ve görünür slotlar)
            Transform targetSlot = FindBestSlot(pointerPos);
            if (!IsValidDropSlot(targetSlot))
            {
                targetSlot = null;
            }

            Tower targetTower = null;

            if (targetSlot != null)
            {
                targetTower = GetTowerInSlot(targetSlot);
            }

            // 2. Raycast ve fiziksel collider'ı yeniden aktif et
            SetRaycastsBlocked(true);
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = true;

            // DURUM 1: Hedef slotta başka bir kule var -> MERGE veya SWAP
            if (targetTower != null && targetTower != tower)
            {
                // Aynı seviyedeyse -> MERGE (Birleşme)
                if (CanMergeWith(targetTower))
                {
                    Debug.Log($"[{nameof(TowerMovementController)}] Merge tetiklendi: {tower.name} (Tier {tower.Data?.Tier}) + {targetTower.name} (Tier {targetTower.Data?.Tier})");
                    OnMergeTriggered?.Invoke(tower, targetTower);
                    return;
                }
                else
                {
                    // Farklı seviyedeyse -> SWAP (İki kulenin slotlarını karşılıklı değiştir)
                    Transform origin = _originalSlot != null ? _originalSlot : currentSlot;
                    Transform target = targetSlot;

                    if (origin != null && target != null && origin != target)
                    {
                        Debug.Log($"[{nameof(TowerMovementController)}] Kuleler yer değiştiriyor (Swap): {tower.name} -> {target.name}, {targetTower.name} -> {origin.name}");
                        targetTower.MovementController.SetCurrentSlot(origin, animate: true);
                        SetCurrentSlot(target, animate: true);
                        OnPlacedOnSlot?.Invoke(tower, target);
                        GameManager.Instance?.NotifyBoardSlotsChanged();
                        return;
                    }
                }
            }

            // DURUM 2: Hedef slot boş -> YENİ SLOTA YERLEŞ
            if (targetSlot != null && targetSlot != currentSlot)
            {
                SetCurrentSlot(targetSlot, animate: true);
                OnPlacedOnSlot?.Invoke(tower, targetSlot);
                GameManager.Instance?.NotifyBoardSlotsChanged();
                Debug.Log($"[{nameof(TowerMovementController)}] Kule yeni slota taşındı: {targetSlot.name}");
                return;
            }

            // DURUM 3: Aynı slota bırakıldı veya geçersiz alan -> ESKİ SLOTA GERİ DÖN (Snap-back)
            Transform returnSlot = _originalSlot != null ? _originalSlot : currentSlot;
            Debug.Log($"[{nameof(TowerMovementController)}] Eski slota dönülüyor: {(returnSlot != null ? returnSlot.name : "Yok")}");
            SetCurrentSlot(returnSlot, animate: true);
            OnSnapBack?.Invoke();
        }

        /// <summary>
        /// Kuleyi hedef slota bağlar ve slotun tam merkezine pürüzsüz yapıştırır.
        /// </summary>
        public void SetCurrentSlot(Transform slot, bool animate = true, bool snapImmediate = false)
        {
            if (slot == null) return;
            StopSnapAnimation();

            if (snapImmediate)
            {
                animate = false;
            }

            currentSlot = slot;
            _originalSlot = slot;

            // Slot altına ebeveynle
            transform.SetParent(slot, true);
            transform.SetAsLastSibling();
            transform.localScale = Vector3.one;

            // Slotun boyutunu veya layout'unu genişletmemesi için ignoreLayout aktif edilir
            UnityEngine.UI.LayoutElement le = GetComponent<UnityEngine.UI.LayoutElement>() ?? gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.ignoreLayout = true;

            // Z derinliğini UI düzlemine sıfırla
            Vector3 curLocal = transform.localPosition;
            transform.localPosition = new Vector3(curLocal.x, curLocal.y, 0f);

            if (_rectTransform != null)
            {
                _rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                _rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                _rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _rectTransform.sizeDelta = new Vector2(150f, 150f);
            }

            if (!animate)
            {
                _isSnapping = false;
                transform.localPosition = Vector3.zero;
                if (_rectTransform != null)
                {
                    _rectTransform.anchoredPosition = Vector2.zero;
                }
            }
            else
            {
                _snapCoroutine = StartCoroutine(SnapCoroutine());
            }
        }

        /// <summary>
        /// 120ms'lik akıcı bir Ease-Out eğrisiyle kulenin slot merkezine kaymasını sağlar.
        /// </summary>
        private IEnumerator SnapCoroutine()
        {
            _isSnapping = true;
            Vector2 startPos = _rectTransform != null ? _rectTransform.anchoredPosition : (Vector2)transform.localPosition;
            float elapsed = 0f;
            float duration = Mathf.Max(0.05f, snapDuration);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                // Ease-Out Sinüs eğrisi
                float ease = Mathf.Sin(t * Mathf.PI * 0.5f);

                if (_rectTransform != null)
                {
                    _rectTransform.anchoredPosition = Vector2.Lerp(startPos, Vector2.zero, ease);
                }
                else
                {
                    transform.localPosition = Vector3.Lerp(startPos, Vector3.zero, ease);
                }
                yield return null;
            }

            if (_rectTransform != null)
            {
                _rectTransform.anchoredPosition = Vector2.zero;
            }
            transform.localPosition = Vector3.zero;
            _isSnapping = false;
            _snapCoroutine = null;
        }

        public void StopSnapAnimation()
        {
            if (_snapCoroutine != null)
            {
                StopCoroutine(_snapCoroutine);
                _snapCoroutine = null;
            }
            _isSnapping = false;
        }

        /// <summary>
        /// Hem kule merkezine hem de imlece olan mesafeyi değerlendirerek MergeGrid ve ActiveTowersBG'deki en yakın slotu bulur.
        /// </summary>
        private Transform FindBestSlot(Vector2 pointerPos)
        {
            List<Transform> allSlots = GetAllCandidateSlots();
            if (allSlots.Count == 0) return null;

            Camera cam = GetEventCamera();

            Transform bestSlot = null;
            float minDistance = float.MaxValue;

            Vector2 towerScreenPos = RectTransformUtility.WorldToScreenPoint(cam, transform.position);

            for (int i = 0; i < allSlots.Count; i++)
            {
                Transform slot = allSlots[i];
                if (!IsValidDropSlot(slot)) continue;

                Vector2 slotScreenPos = RectTransformUtility.WorldToScreenPoint(cam, slot.position);
                float distToTower = Vector2.Distance(slotScreenPos, towerScreenPos);
                float distToPointer = Vector2.Distance(slotScreenPos, pointerPos);
                float effectiveDist = Mathf.Min(distToTower, distToPointer);

                if (effectiveDist < minDistance)
                {
                    minDistance = effectiveDist;
                    bestSlot = slot;
                }
            }

            if (minDistance <= snapThreshold)
            {
                return bestSlot;
            }

            return null;
        }

        /// <summary>
        /// Hedef slotun kule bırakma/taşıma için aktif, görünür ve geçerli olup olmadığını doğrular.
        /// Görünmeyen, devre dışı veya imha edilmiş aktif slotlara yerleştirmeyi engeller.
        /// </summary>
        public bool IsValidDropSlot(Transform slot)
        {
            if (slot == null || !slot.gameObject.activeInHierarchy)
                return false;

            if (GameManager.Instance != null && GameManager.Instance.IsSlotDestroyed(slot))
                return false;

            bool isActiveCombatSlot = GameManager.Instance != null && GameManager.Instance.GetLaneOfSlot(slot) >= 0;
            if (isActiveCombatSlot)
            {
                UnityEngine.UI.Image img = slot.GetComponent<UnityEngine.UI.Image>();
                if (img != null && (!img.enabled || img.color.a <= 0.05f))
                {
                    return false;
                }

                Collider2D col = slot.GetComponent<Collider2D>();
                if (col != null && !col.enabled)
                {
                    return false;
                }
            }

            return true;
        }

        private Camera GetEventCamera(PointerEventData eventData = null)
        {
            if (eventData != null && eventData.pressEventCamera != null)
            {
                return eventData.pressEventCamera;
            }

            if (_parentCanvas == null)
            {
                _parentCanvas = GetComponentInParent<Canvas>();
            }

            if (_parentCanvas == null)
            {
                GameObject canvasObj = GameObject.Find("GameplayCanvas");
                if (canvasObj != null)
                {
                    _parentCanvas = canvasObj.GetComponent<Canvas>();
                }
            }

            if (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                return _parentCanvas.worldCamera != null ? _parentCanvas.worldCamera : Camera.main;
            }

            return null;
        }

        /// <summary>
        /// Sahnedeki tüm geçerli slotları toplar (MergeGrid slotları + ActiveTowersBG slotları).
        /// </summary>
        private List<Transform> GetAllCandidateSlots()
        {
            List<Transform> list = new List<Transform>();

            // 1. GameManager içindeki GridSlots
            if (GameManager.Instance != null && GameManager.Instance.GridSlots != null)
            {
                for (int i = 0; i < GameManager.Instance.GridSlots.Length; i++)
                {
                    Transform s = GameManager.Instance.GridSlots[i];
                    if (s != null && !list.Contains(s))
                    {
                        list.Add(s);
                    }
                }
            }

            // 2. ActiveTowersBG altındaki slotlar
            GameObject activeBg = GameObject.Find("ActiveTowersBG");
            if (activeBg != null)
            {
                Transform[] activeChildren = activeBg.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < activeChildren.Length; i++)
                {
                    Transform t = activeChildren[i];
                    if (t != activeBg.transform && t.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0 && !list.Contains(t))
                    {
                        if (t.gameObject.activeInHierarchy && (GameManager.Instance == null || !GameManager.Instance.IsSlotDestroyed(t)))
                        {
                            list.Add(t);
                        }
                    }
                }
            }

            // 3. MergeGrid altındaki tüm slotlar (yedek doğrulama)
            GameObject mergeGrid = GameObject.Find("MergeGrid");
            if (mergeGrid != null)
            {
                Transform[] gridChildren = mergeGrid.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < gridChildren.Length; i++)
                {
                    Transform t = gridChildren[i];
                    if (t != mergeGrid.transform && t.name.IndexOf("Slot", StringComparison.OrdinalIgnoreCase) >= 0 && !list.Contains(t))
                    {
                        list.Add(t);
                    }
                }
            }

            return list;
        }

        /// <summary>
        /// Belirtilen slot içinde oturan kuleyi döner.
        /// </summary>
        private Tower GetTowerInSlot(Transform slot)
        {
            if (slot == null) return null;
            Tower[] towers = slot.GetComponentsInChildren<Tower>(true);
            for (int i = 0; i < towers.Length; i++)
            {
                if (towers[i] != tower && towers[i].gameObject.activeInHierarchy)
                {
                    return towers[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Sürükleme veya reddedilen merge sonrası kuleyi başlangıç slotuna güvenli şekilde geri döndürür.
        /// </summary>
        public void SnapBackToOriginalSlot(bool animate = true)
        {
            Transform returnSlot = _originalSlot != null ? _originalSlot : currentSlot;
            if (returnSlot != null)
            {
                SetCurrentSlot(returnSlot, animate: animate);
            }
            OnSnapBack?.Invoke();
        }

        private bool CanMergeWith(Tower otherTower)
        {
            if (otherTower == null || tower == null || otherTower == tower) return false;

            if (GameManager.Instance != null)
            {
                return GameManager.Instance.CanMergeTowers(tower, otherTower, out _);
            }

            if (tower.Data != null && otherTower.Data != null)
            {
                return tower.Data.Tier == otherTower.Data.Tier &&
                       tower.Data.Tier >= 1 &&
                       tower.Data.Tier < GameManager.MaxMergeTier;
            }

            return false;
        }

        /// <summary>
        /// Sürükleme sırasında imlecin işaret ettiği slot/kule için Merge önizlemesini ve koridor boşalma bilgisini yayınlar.
        /// </summary>
        public void UpdateDragPreview(Vector2 pointerPos)
        {
            if (!_isDragging || tower == null) return;

            Transform hoveredSlot = FindBestSlot(pointerPos);
            if (!IsValidDropSlot(hoveredSlot))
            {
                hoveredSlot = null;
            }

            Tower targetTower = hoveredSlot != null ? GetTowerInSlot(hoveredSlot) : null;
            GameManager.MergePreviewInfo? previewInfo = null;

            if (GameManager.Instance != null)
            {
                if (targetTower != null && targetTower != tower &&
                    GameManager.Instance.TryGetMergePreview(tower, targetTower, _originalSlot, out GameManager.MergePreviewInfo computed))
                {
                    previewInfo = computed;
                }
                else if (_originalSlot != null && hoveredSlot != _originalSlot)
                {
                    int originLane = GameManager.Instance.GetLaneOfSlot(_originalSlot);
                    if (originLane >= 0)
                    {
                        previewInfo = new GameManager.MergePreviewInfo
                        {
                            IsValid = false,
                            CurrentTier = tower.Data != null ? tower.Data.Tier : 1,
                            NextTier = tower.Data != null ? tower.Data.Tier : 1,
                            WillVacateActiveLane = true,
                            VacatedLaneIndex = originLane,
                            SourceOriginSlot = _originalSlot,
                            TargetSlot = hoveredSlot
                        };
                    }
                }
            }

            OnDragPreviewUpdated?.Invoke(tower, _originalSlot, hoveredSlot, previewInfo);
        }

        /// <summary>
        /// Sürükleme anında kulenin diğer tüm UI'ların üzerinde görünmesini sağlayan üst katmanı döner.
        /// </summary>
        private Transform GetDragLayer()
        {
            if (_parentCanvas == null)
            {
                _parentCanvas = GetComponentInParent<Canvas>();
            }

            if (_parentCanvas == null)
            {
                GameObject canvasObj = GameObject.Find("GameplayCanvas");
                if (canvasObj != null)
                {
                    _parentCanvas = canvasObj.GetComponent<Canvas>();
                }
            }

            if (_parentCanvas == null) return transform.root;

            Transform dl = _parentCanvas.transform.Find("DragLayer");
            if (dl == null)
            {
                GameObject dlObj = new GameObject("DragLayer", typeof(RectTransform));
                dl = dlObj.transform;
                dl.SetParent(_parentCanvas.transform, false);
                RectTransform rt = dlObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
            }
            if (!dl.gameObject.activeSelf)
            {
                dl.gameObject.SetActive(true);
            }
            dl.SetAsLastSibling();
            return dl;
        }
    }
}
