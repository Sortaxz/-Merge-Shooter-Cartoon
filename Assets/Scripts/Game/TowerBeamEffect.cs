using System;
using System.Collections;
using UnityEngine;
using Game.Data;

namespace Game
{
    /// <summary>
    /// Kulelerin namlusundan yukarı doğru akan lazer / mermi ışını (Bullet Stream) efektini
    /// LineRenderer ve özel shader kullanarak yöneten bileşen.
    /// Dikey sütun (lane) boyunca yeşil damla mermilerin akışını sağlar.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public class TowerBeamEffect : MonoBehaviour
    {
        [Header("Bileşen Referansları")]
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private Tower tower;
        [SerializeField] private TowerCombatController combatController;
        [SerializeField] private Transform firePoint;

        [Header("Işın (Beam) Geometrisi")]
        [Tooltip("Işının genişliği (UI pikselleriyle orantılı, namlu genişliğinde ~34-40)")]
        [SerializeField] private float beamWidth = 36f;

        [Tooltip("LineRenderer mermi ışınının dikey uzunluğu (UI pikselleri cinsinden, örn: 500 - 1800)")]
        [UnityEngine.Serialization.FormerlySerializedAs("defaultBeamLength")]
        [Range(100f, 2500f)]
        [SerializeField] private float beamLength = 1100f;

        [Tooltip("True ise ışın uzunluğu hedef olsa da olmasa da daima ayarlanan 'beamLength' değerinde sabit kalır. False ise hedefe ulaştığında hedef noktasında sonlanır.")]
        [SerializeField] private bool useFixedLength = false;

        [Header("Mermi Akış Animasyonu")]
        [Tooltip("Mermilerin ışın boyunca yukarıya doğru hareket hızı (Slider ile gerçek zamanlı ayarlanabilir)")]
        [Range(1f, 30f)]
        [SerializeField] private float scrollSpeed = 6.5f;

        [Tooltip("Mermiler arasındaki dikey piksel mesafesi (2. görseldeki gibi akıcı damla aralığı ~75px)")]
        [SerializeField] private float bulletSpacing = 75f;

        [Tooltip("Mermi dokusu (Assets/Picture/Bullets/2.png veya 1.png)")]
        [SerializeField] private Texture2D bulletTexture;

        [Header("Renk & Işıma (Vibrant Neon)")]
        [Tooltip("Işın rengi. 2. görseldeki parlak neon yeşili varsayılandır.")]
        [SerializeField] private Color beamColor = new Color(0.2f, 1.0f, 0.35f, 1.0f);

        [Header("Çift Işın (Dual Beam)")]
        [Tooltip("Yan yana çift mermi sütunu. 2. görsel tekli mermi akışıdır (false).")]
        [SerializeField] private bool isDualBeam = false;

        [Tooltip("Çift ışınlar arasındaki yatay mesafe")]
        [SerializeField] private float dualBeamSpacing = 28f;

        [Header("Atış Darbesi (Fire Pulse)")]
        [Tooltip("Her atış anında ışının genişleme çarpanı")]
        [SerializeField] private float pulseScale = 1.2f;

        [Tooltip("Atış darbesinin sönümlenme süresi")]
        [SerializeField] private float pulseDuration = 0.08f;

        [Header("Katman & Sorting")]
        [Tooltip("LineRenderer sorting order (UI elemanlarının önünde görünmesi için 50+)")]
        [SerializeField] private int sortingOrder = 50;

        [Header("Görsel Çizgi Ayarları")]
        [Tooltip("Kulelerin nişan alma çizgisinin (LineRenderer) ekranda görünüp görünmeyeceği.")]
        [SerializeField] private bool showAimLine = true;

        #region Runtime State
        private LineRenderer _secondLineRenderer;
        private Material _materialInstance;
        private float _currentUvOffset;
        private bool _isVisible = false;
        private Coroutine _pulseCoroutine;
        private float _currentWidthMultiplier = 1f;
        private Enemy _currentTarget;
        private bool _isInitialized = false;

        private static readonly int PropMainTex = Shader.PropertyToID("_MainTex");
        private static readonly int PropColor = Shader.PropertyToID("_Color");
        private static readonly int PropScrollSpeed = Shader.PropertyToID("_ScrollSpeed");
        private static readonly int PropTiling = Shader.PropertyToID("_Tiling");
        private static readonly int PropUvOffset = Shader.PropertyToID("_UvOffset");
        #endregion

        #region Properties
        public LineRenderer LineRenderer => lineRenderer;
        public float BeamWidth => beamWidth;
        public float BeamLength
        {
            get => beamLength;
            set
            {
                beamLength = Mathf.Max(10f, value);
                UpdateBeamPositions();
            }
        }
        public float DefaultBeamLength
        {
            get => beamLength;
            set => BeamLength = value;
        }
        public bool UseFixedLength
        {
            get => useFixedLength;
            set => useFixedLength = value;
        }
        public bool IsVisible => _isVisible;
        public bool IsDualBeam => isDualBeam;
        public bool ShowAimLine
        {
            get => showAimLine;
            set
            {
                showAimLine = value;
                SetBeamVisible(_isVisible);
            }
        }
        public float ScrollSpeed
        {
            get => scrollSpeed;
            set
            {
                scrollSpeed = value;
                if (_materialInstance != null && _materialInstance.HasProperty(PropScrollSpeed))
                {
                    _materialInstance.SetFloat(PropScrollSpeed, scrollSpeed);
                }
            }
        }
        #endregion

        /// <summary>
        /// Işın uzunluğunu çalışma anında veya kod üzerinden dinamik olarak ayarlar.
        /// </summary>
        public void SetBeamLength(float newLength)
        {
            beamLength = Mathf.Max(10f, newLength);
            UpdateBeamPositions();
        }

        private void OnValidate()
        {
            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
            }

            if (lineRenderer != null)
            {
                lineRenderer.textureMode = LineTextureMode.Stretch;
                lineRenderer.textureScale = Vector2.one;

                Material targetMat = _materialInstance != null ? _materialInstance : lineRenderer.sharedMaterial;
                if (targetMat != null)
                {
                    if (targetMat.HasProperty(PropScrollSpeed))
                    {
                        targetMat.SetFloat(PropScrollSpeed, scrollSpeed);
                    }
                    if (targetMat.HasProperty(PropColor))
                    {
                        targetMat.SetColor(PropColor, beamColor);
                    }
                    if (bulletTexture != null && targetMat.HasProperty(PropMainTex))
                    {
                        targetMat.SetTexture(PropMainTex, bulletTexture);
                    }
                }

                Transform existingChild = transform.Find("SecondBeam");
                if (existingChild != null)
                {
                    _secondLineRenderer = existingChild.GetComponent<LineRenderer>();
                    if (_secondLineRenderer != null)
                    {
                        _secondLineRenderer.enabled = isDualBeam;
                        SynchronizeSecondLineRenderer();
                    }
                }

                UpdateBeamPositions();
            }
        }

        private void Awake()
        {
            InitializeComponents();
        }

        private void Start()
        {
            ApplyTierDefaults();
            ConfigureCanvasRenderMode();
        }

        private void OnEnable()
        {
            if (combatController != null)
            {
                combatController.OnFired += HandleFired;
            }
        }

        private void OnDisable()
        {
            if (combatController != null)
            {
                combatController.OnFired -= HandleFired;
            }

            SetBeamVisible(false);
        }

        private void OnDestroy()
        {
            if (_materialInstance != null)
            {
                Destroy(_materialInstance);
                _materialInstance = null;
            }
        }

        private void Update()
        {
            if (!_isVisible)
            {
                if (lineRenderer != null && lineRenderer.enabled)
                {
                    lineRenderer.enabled = false;
                }

                if (_secondLineRenderer != null && _secondLineRenderer.enabled)
                {
                    _secondLineRenderer.enabled = false;
                }
                return;
            }

            if (lineRenderer != null && !lineRenderer.enabled)
            {
                lineRenderer.enabled = true;
            }

            if (isDualBeam)
            {
                if (_secondLineRenderer == null)
                {
                    EnsureSecondLineRenderer();
                }

                if (_secondLineRenderer != null && !_secondLineRenderer.enabled)
                {
                    _secondLineRenderer.enabled = true;
                }
            }
            else
            {
                // Çift ışın modu kapalıysa sahnedeki/prefabteki SecondBeam alt objesini tamamen temizle
                if (_secondLineRenderer != null)
                {
                    Destroy(_secondLineRenderer.gameObject);
                    _secondLineRenderer = null;
                }
                else
                {
                    Transform orphan = transform.Find("SecondBeam");
                    if (orphan != null)
                    {
                        Destroy(orphan.gameObject);
                    }
                }
            }

            AnimateTextureScroll();
            UpdateBeamPositions();
        }

        /// <summary>
        /// Gerekli bileşenleri bulur, bağlar ve LineRenderer parametrelerini ayarlar.
        /// </summary>
        public void InitializeComponents()
        {
            if (_isInitialized) return;

            if (lineRenderer == null)
            {
                lineRenderer = GetComponent<LineRenderer>();
                if (lineRenderer == null)
                {
                    lineRenderer = gameObject.AddComponent<LineRenderer>();
                }
            }

            if (tower == null)
            {
                tower = GetComponentInParent<Tower>();
            }

            if (combatController == null && tower != null)
            {
                combatController = tower.CombatController ?? tower.GetComponent<TowerCombatController>();
            }

            if (firePoint == null)
            {
                firePoint = transform;
            }

            ConfigureLineRenderer(lineRenderer, ref _materialInstance);

            if (isDualBeam)
            {
                EnsureSecondLineRenderer();
            }

            _isInitialized = true;
        }

        /// <summary>
        /// Tekil bir LineRenderer nesnesinin tüm parametrelerini yapılandırır.
        /// </summary>
        private void ConfigureLineRenderer(LineRenderer lr, ref Material matInstance)
        {
            if (lr == null) return;

            // Canvas ve Tower ile tam orantılı çalışması için Local Space ve Stretch kullanılır
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.textureMode = LineTextureMode.Stretch;
            lr.alignment = LineAlignment.View;
            lr.sortingOrder = sortingOrder;
            lr.sortingLayerName = "Default";
            lr.startColor = Color.white;
            lr.endColor = Color.white;
            lr.numCornerVertices = 0;
            lr.numCapVertices = 0;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            lr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            lr.textureScale = Vector2.one;

            // Malzeme oluşturma
            if (matInstance == null)
            {
                Material sourceMat = lineRenderer != null && lineRenderer.sharedMaterial != null 
                    ? lineRenderer.sharedMaterial 
                    : lr.sharedMaterial;

                if (sourceMat != null && sourceMat.shader != null && sourceMat.shader.name == "Custom/BulletStream")
                {
                    matInstance = new Material(sourceMat)
                    {
                        name = $"{gameObject.name}_BeamMaterial"
                    };
                }
                else
                {
                    Shader shader = Shader.Find("Custom/BulletStream");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    if (shader == null) shader = Shader.Find("UI/Default");
                    if (shader == null) shader = Shader.Find("Unlit/Transparent");

                    matInstance = new Material(shader)
                    {
                        name = $"{gameObject.name}_BeamMaterial"
                    };
                }
            }

            if (bulletTexture == null)
            {
                bulletTexture = Resources.Load<Texture2D>("Picture/Bullets/2");
                if (bulletTexture == null) bulletTexture = Resources.Load<Texture2D>("Picture/Bullets/1");
            }

            if (bulletTexture != null)
            {
                matInstance.mainTexture = bulletTexture;
                if (matInstance.HasProperty(PropMainTex))
                {
                    matInstance.SetTexture(PropMainTex, bulletTexture);
                }
            }

            matInstance.color = beamColor;
            if (matInstance.HasProperty(PropColor))
            {
                matInstance.SetColor(PropColor, beamColor);
            }

            if (matInstance.HasProperty(PropScrollSpeed))
            {
                matInstance.SetFloat(PropScrollSpeed, scrollSpeed);
            }

            lr.material = matInstance;
            float canvasScale = GetCanvasScale();
            float initialWidth = beamWidth * canvasScale;
            lr.startWidth = initialWidth;
            lr.endWidth = initialWidth;
            lr.SetPosition(0, new Vector3(0f, 0f, -0.1f));
            lr.SetPosition(1, new Vector3(0f, beamLength, -0.1f));
            lr.enabled = _isVisible && showAimLine;
        }

        /// <summary>
        /// İkinci LineRenderer nesnesinin tüm görsel özelliklerini ve materyalini
        /// birinci LineRenderer ile birebir eşler (klonlar).
        /// </summary>
        public void SynchronizeSecondLineRenderer()
        {
            if (_secondLineRenderer == null || lineRenderer == null) return;

            Transform secondTr = _secondLineRenderer.transform;
            secondTr.localPosition = Vector3.zero;
            secondTr.localRotation = Quaternion.identity;
            secondTr.localScale = Vector3.one;

            _secondLineRenderer.useWorldSpace = lineRenderer.useWorldSpace;
            _secondLineRenderer.positionCount = lineRenderer.positionCount;
            _secondLineRenderer.textureMode = lineRenderer.textureMode;
            _secondLineRenderer.textureScale = lineRenderer.textureScale;
            _secondLineRenderer.alignment = lineRenderer.alignment;
            _secondLineRenderer.sortingLayerID = lineRenderer.sortingLayerID;
            _secondLineRenderer.sortingLayerName = lineRenderer.sortingLayerName;
            _secondLineRenderer.sortingOrder = lineRenderer.sortingOrder;
            _secondLineRenderer.startColor = lineRenderer.startColor;
            _secondLineRenderer.endColor = lineRenderer.endColor;
            _secondLineRenderer.colorGradient = lineRenderer.colorGradient;
            _secondLineRenderer.widthMultiplier = 1f;
            _secondLineRenderer.startWidth = lineRenderer.startWidth;
            _secondLineRenderer.endWidth = lineRenderer.endWidth;
            _secondLineRenderer.numCornerVertices = lineRenderer.numCornerVertices;
            _secondLineRenderer.numCapVertices = lineRenderer.numCapVertices;
            _secondLineRenderer.shadowCastingMode = lineRenderer.shadowCastingMode;
            _secondLineRenderer.receiveShadows = lineRenderer.receiveShadows;
            _secondLineRenderer.lightProbeUsage = lineRenderer.lightProbeUsage;
            _secondLineRenderer.reflectionProbeUsage = lineRenderer.reflectionProbeUsage;
            _secondLineRenderer.shadowBias = lineRenderer.shadowBias;
            _secondLineRenderer.generateLightingData = lineRenderer.generateLightingData;
            _secondLineRenderer.maskInteraction = lineRenderer.maskInteraction;

            // Her iki LineRenderer da aynı materyali ve shader'ı kullanır
            Material targetMat = _materialInstance != null ? _materialInstance : lineRenderer.sharedMaterial;
            if (targetMat != null)
            {
                _secondLineRenderer.sharedMaterial = targetMat;
            }
        }

        /// <summary>
        /// Çift ışın modu için 2. LineRenderer alt objesini oluşturur ve bağlar.
        /// </summary>
        private void EnsureSecondLineRenderer()
        {
            if (!Application.isPlaying)
                return;

            if (_secondLineRenderer == null)
            {
                Transform child = transform.Find("SecondBeam");
                GameObject secondObj = child != null ? child.gameObject : null;

                if (secondObj == null)
                {
                    secondObj = new GameObject("SecondBeam");
                    secondObj.transform.SetParent(transform, false);
                }

                secondObj.transform.localPosition = Vector3.zero;
                secondObj.transform.localRotation = Quaternion.identity;
                secondObj.transform.localScale = Vector3.one;

                _secondLineRenderer = secondObj.GetComponent<LineRenderer>();
                if (_secondLineRenderer == null)
                {
                    _secondLineRenderer = secondObj.AddComponent<LineRenderer>();
                }
            }

            SynchronizeSecondLineRenderer();
        }

        /// <summary>
        /// Kulenin Tier seviyesine göre renk ve mermi görselini kademeli olarak senkronize eder.
        /// </summary>
        public void ApplyTierDefaults()
        {
            int tier = tower != null && tower.Data != null ? tower.Data.Tier : 1;

            beamColor = GetTierColor(tier);

            if (bulletTexture == null)
            {
                bulletTexture = GetTierDefaultTexture(tier);
            }

            UpdateMaterialVisuals();
        }

        private Color GetTierColor(int tier)
        {
            switch (tier)
            {
                case 1:  return new Color(0.20f, 1.00f, 0.35f, 1.0f); // Parlak Neon Lime Yeşili
                case 2:  return new Color(0.10f, 1.00f, 0.60f, 1.0f); // Canlı Zümrüt Yeşili
                case 3:  return new Color(0.00f, 0.95f, 1.00f, 1.0f); // Neon Turkuaz / Cyan
                case 4:  return new Color(0.15f, 0.75f, 1.00f, 1.0f); // Elektrik Gökyüzü Mavisi
                case 5:  return new Color(1.00f, 0.85f, 0.15f, 1.0f); // Parlak Altın Sarısı
                case 6:  return new Color(1.00f, 0.50f, 0.10f, 1.0f); // Güneş Alevi Turuncusu
                case 7:  return new Color(1.00f, 0.20f, 0.35f, 1.0f); // Crimson Lazer Kırmızısı
                case 8:  return new Color(0.90f, 0.25f, 1.00f, 1.0f); // Neon Magenta / Fuşya
                case 9:  return new Color(0.65f, 0.40f, 1.00f, 1.0f); // Plazma Moru / Elektrik Mor
                case 10: return new Color(0.85f, 0.98f, 1.00f, 1.0f); // Hiper-Sürücü Arktik Beyaz-Mavi
                default: return new Color(0.20f, 1.00f, 0.35f, 1.0f);
            }
        }

        private Texture2D GetTierDefaultTexture(int tier)
        {
            Texture2D tex = Resources.Load<Texture2D>("Picture/Bullets/2");
            if (tex == null) tex = Resources.Load<Texture2D>("Picture/Bullets/1");
            return tex;
        }

        /// <summary>
        /// Malzemelerin renk ve doku özelliklerini senkronize eder.
        /// </summary>
        public void UpdateMaterialVisuals()
        {
            if (_materialInstance != null)
            {
                _materialInstance.color = beamColor;
                if (_materialInstance.HasProperty(PropColor))
                    _materialInstance.SetColor(PropColor, beamColor);

                if (_materialInstance.HasProperty(PropScrollSpeed))
                    _materialInstance.SetFloat(PropScrollSpeed, scrollSpeed);

                if (bulletTexture != null)
                {
                    _materialInstance.mainTexture = bulletTexture;
                    if (_materialInstance.HasProperty(PropMainTex))
                        _materialInstance.SetTexture(PropMainTex, bulletTexture);
                }
            }

            if (_secondLineRenderer != null)
            {
                Material targetMat = _materialInstance != null ? _materialInstance : (lineRenderer != null ? lineRenderer.sharedMaterial : null);
                if (targetMat != null)
                {
                    _secondLineRenderer.sharedMaterial = targetMat;
                }
            }
        }

        /// <summary>
        /// Canvas'ın ScreenSpaceCamera modunu desteklemesini sağlar.
        /// </summary>
        private void ConfigureCanvasRenderMode()
        {
            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                Camera cam = Camera.main;
                if (cam == null) cam = FindAnyObjectByType<Camera>();

                if (cam != null)
                {
                    parentCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    parentCanvas.worldCamera = cam;
                    parentCanvas.planeDistance = 10f;
                    parentCanvas.sortingOrder = 10;
                }
            }
        }

        /// <summary>
        /// Mermi dokusunu dikey eksende kaydırarak yukarı doğru sürekli akan ışın efekti yaratır.
        /// </summary>
        private void AnimateTextureScroll()
        {
            // Custom/BulletStream shader'ı GPU üzerinde _Time.y * _ScrollSpeed ile pürüzsüz akış sağlar.
            // Standart shader fallback durumunda CPU üzerinden mainTextureOffset güncellenir.
            if (_materialInstance != null && !_materialInstance.HasProperty(PropScrollSpeed))
            {
                _currentUvOffset += scrollSpeed * Time.deltaTime;
                _materialInstance.mainTextureOffset = new Vector2(0f, -_currentUvOffset);
            }
        }

        /// <summary>
        /// Canvas ScreenSpaceCamera modundaki dünya ölçeğini tespit eder.
        /// </summary>
        private float GetCanvasScale()
        {
            Vector3 lossy = transform.lossyScale;
            if (lossy.x > 0.00001f)
            {
                return lossy.x;
            }

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null && parentCanvas.transform.lossyScale.x > 0.00001f)
            {
                return parentCanvas.transform.lossyScale.x;
            }

            return 0.006f;
        }

        /// <summary>
        /// Işının başlangıç ve bitiş koordinatlarını günceller (Local Space).
        /// Başlangıç noktası kule namlusu (0,0,0), bitiş noktası hedefin kuleye göre lokal pozisyonu (0, beamLength, 0).
        /// </summary>
        private void UpdateBeamPositions()
        {
            Vector3 startPos = new Vector3(0f, 0f, -0.1f);

            float currentLength = beamLength;
            if (!useFixedLength && _currentTarget != null && _currentTarget.gameObject.activeInHierarchy)
            {
                Vector3 targetLocal = transform.InverseTransformPoint(_currentTarget.transform.position);
                currentLength = Mathf.Clamp(targetLocal.y, 60f, beamLength);
            }

            Vector3 endPos = new Vector3(0f, currentLength, -0.1f);
            
            // LineRenderer genişliği Dünya Birimi (World Units) cinsindendir.
            // Canvas UI pikselini (36px) doğru ekrana yansıtmak için Canvas scale ile çarpılır.
            float canvasScale = GetCanvasScale();
            float currentWidth = beamWidth * canvasScale * _currentWidthMultiplier;

            // Dokunun sünmeden mesafeye göre eşit aralıklarla tekrarlanması (Tiling)
            float tiling = Mathf.Max(1f, currentLength / bulletSpacing);

            Material targetMat = _materialInstance != null ? _materialInstance : lineRenderer.sharedMaterial;
            if (targetMat != null)
            {
                if (targetMat.HasProperty(PropTiling))
                {
                    targetMat.SetFloat(PropTiling, tiling);
                }
                if (targetMat.HasProperty(PropScrollSpeed))
                {
                    targetMat.SetFloat(PropScrollSpeed, scrollSpeed);
                }
                if (targetMat.HasProperty(PropColor))
                {
                    targetMat.SetColor(PropColor, beamColor);
                }
                if (bulletTexture != null && targetMat.HasProperty(PropMainTex))
                {
                    targetMat.SetTexture(PropMainTex, bulletTexture);
                }
                targetMat.mainTextureScale = Vector2.one;
            }

            if (!isDualBeam)
            {
                if (lineRenderer != null)
                {
                    lineRenderer.widthMultiplier = 1f;
                    lineRenderer.startWidth = currentWidth;
                    lineRenderer.endWidth = currentWidth;
                    lineRenderer.sharedMaterial = targetMat;
                    lineRenderer.SetPosition(0, startPos);
                    lineRenderer.SetPosition(1, endPos);
                    lineRenderer.enabled = _isVisible && showAimLine;
                }

                if (_secondLineRenderer != null)
                {
                    _secondLineRenderer.enabled = false;
                }
            }
            else
            {
                if (_secondLineRenderer == null)
                {
                    if (Application.isPlaying)
                    {
                        EnsureSecondLineRenderer();
                    }
                    else
                    {
                        Transform child = transform.Find("SecondBeam");
                        if (child != null)
                        {
                            _secondLineRenderer = child.GetComponent<LineRenderer>();
                        }
                    }
                }

                if (_secondLineRenderer != null)
                {
                    SynchronizeSecondLineRenderer();
                }

                Vector3 offset = Vector3.right * (dualBeamSpacing * 0.5f);

                if (lineRenderer != null)
                {
                    lineRenderer.widthMultiplier = 1f;
                    lineRenderer.startWidth = currentWidth;
                    lineRenderer.endWidth = currentWidth;
                    lineRenderer.sharedMaterial = targetMat;
                    lineRenderer.SetPosition(0, startPos - offset);
                    lineRenderer.SetPosition(1, endPos - offset);
                    lineRenderer.enabled = _isVisible && showAimLine;
                }

                if (_secondLineRenderer != null)
                {
                    _secondLineRenderer.enabled = _isVisible && showAimLine;
                    _secondLineRenderer.widthMultiplier = 1f;
                    _secondLineRenderer.startWidth = currentWidth;
                    _secondLineRenderer.endWidth = currentWidth;
                    _secondLineRenderer.textureMode = lineRenderer.textureMode;
                    _secondLineRenderer.textureScale = lineRenderer.textureScale;
                    _secondLineRenderer.sharedMaterial = targetMat;
                    _secondLineRenderer.SetPosition(0, startPos + offset);
                    _secondLineRenderer.SetPosition(1, endPos + offset);
                }
            }
        }

        /// <summary>
        /// Işının görünürlük durumunu ayarlar.
        /// </summary>
        public void SetBeamVisible(bool visible)
        {
            _isVisible = visible;
            bool canShow = visible && showAimLine;

            if (lineRenderer != null)
            {
                lineRenderer.enabled = canShow;
            }

            if (_secondLineRenderer != null)
            {
                _secondLineRenderer.enabled = canShow && isDualBeam;
            }
        }

        /// <summary>
        /// Hedef düşmanı günceller.
        /// </summary>
        public void UpdateTarget(Enemy target)
        {
            _currentTarget = target;
        }

        private void HandleFired(Enemy target, float damage, bool isHit)
        {
            _currentTarget = target;
            TriggerFirePulse(target, isHit);
        }

        /// <summary>
        /// Her atış anında ışının genişliğini anlık olarak yükselterek atış hissi verir.
        /// </summary>
        public void TriggerFirePulse(Enemy target, bool isHit)
        {
            _currentTarget = target;

            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
            }

            if (gameObject.activeInHierarchy)
            {
                _pulseCoroutine = StartCoroutine(PulseCoroutine());
            }
        }

        private IEnumerator PulseCoroutine()
        {
            _currentWidthMultiplier = pulseScale;
            float elapsed = 0f;

            while (elapsed < pulseDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / pulseDuration;
                _currentWidthMultiplier = Mathf.Lerp(pulseScale, 1f, t);
                yield return null;
            }

            _currentWidthMultiplier = 1f;
            _pulseCoroutine = null;
        }
    }
}

