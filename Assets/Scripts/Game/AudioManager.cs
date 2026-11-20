using System;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    /// <summary>
    /// Oyun içi arka plan müziği (BGM) ve ses efektlerini yöneten merkezi ses yöneticisi.
    /// PlayerPrefs üzerinde müziğin açık/kapalı durumunu saklar ve sahne başlangıcında bu değere göre müziği başlatır.
    /// TopBar üzerindeki ses/müzik butonuna tıklandığında durumu değiştirir ve ikon görselini günceller.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const string BGM_PREF_KEY = "BGM_Enabled";

        [Header("Ses Kaynakları")]
        [Tooltip("Arka plan müziğini çalan AudioSource bileşeni.")]
        [SerializeField] private AudioSource musicSource;

        [Tooltip("Oynatılacak gameplay arka plan müziği.")]
        [SerializeField] private AudioClip gameplayBgmClip;

        [Header("UI & İkon Referansları")]
        [Tooltip("Müzik açma/kapama butonu.")]
        [SerializeField] private Button soundButton;

        [Tooltip("Müzik açma/kapama butonunun Image bileşeni.")]
        [SerializeField] private Image soundButtonImage;

        [Tooltip("Müzik açıkken gösterilecek ikon.")]
        [SerializeField] private Sprite soundOnSprite;

        [Tooltip("Müzik kapalıyken gösterilecek ikon.")]
        [SerializeField] private Sprite soundOffSprite;

        [Header("Müzik Ayarları")]
        [Range(0f, 1f)]
        [SerializeField] private float musicVolume = 0.75f;

        #region Events
        /// <summary>
        /// Müzik durumu değiştiğinde tetiklenir: (bool isEnabled).
        /// </summary>
        public static event Action<bool> OnMusicStateChanged;
        #endregion

        public bool IsMusicEnabled
        {
            get => PlayerPrefs.GetInt(BGM_PREF_KEY, 1) == 1;
            private set
            {
                PlayerPrefs.SetInt(BGM_PREF_KEY, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            EnsureAudioSource();
            EnsureSprites();
            EnsureUIReferences();
        }

        private void Start()
        {
            // Kayıtlı müzik durumuna göre başlangıçta müziği çal veya sessize al
            ApplySavedMusicState();

            // Buton tıklama dinleyicisini bağla
            if (soundButton != null)
            {
                soundButton.onClick.RemoveListener(ToggleMusic);
                soundButton.onClick.AddListener(ToggleMusic);
            }
        }

        private void OnDestroy()
        {
            if (soundButton != null)
            {
                soundButton.onClick.RemoveListener(ToggleMusic);
            }
        }

        /// <summary>
        /// AudioSource bileşeninin varlığını ve ayarlarını doğrular.
        /// </summary>
        private void EnsureAudioSource()
        {
            if (musicSource == null)
            {
                musicSource = GetComponent<AudioSource>();
                if (musicSource == null)
                {
                    musicSource = gameObject.AddComponent<AudioSource>();
                }
            }

            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;

            if (gameplayBgmClip == null)
            {
                gameplayBgmClip = Resources.Load<AudioClip>("Audio/BGM_Gameplay");
            }

            if (gameplayBgmClip != null)
            {
                musicSource.clip = gameplayBgmClip;
            }
        }

        /// <summary>
        /// Ses butonunun açık/kapalı ikonlarını bulur veya Resources üzerinden yükler.
        /// </summary>
        private void EnsureSprites()
        {
            if (soundOnSprite == null)
            {
                soundOnSprite = Resources.Load<Sprite>("Picture/User interfaces/game play area Ui/sound on");
            }
            if (soundOffSprite == null)
            {
                soundOffSprite = Resources.Load<Sprite>("Picture/User interfaces/game play area Ui/sound off ");
            }
        }

        /// <summary>
        /// Sahnedeki ses açma/kapama butonu ve görselini tespit eder.
        /// </summary>
        private void EnsureUIReferences()
        {
            if (soundButton == null || soundButtonImage == null)
            {
                GameObject btnObj = GameObject.Find("SettingsBtn");
                if (btnObj != null)
                {
                    if (soundButton == null)
                    {
                        soundButton = btnObj.GetComponent<Button>();
                        if (soundButton == null)
                        {
                            soundButton = btnObj.AddComponent<Button>();
                        }
                    }

                    if (soundButtonImage == null)
                    {
                        soundButtonImage = btnObj.GetComponent<Image>();
                    }
                }
            }
        }

        /// <summary>
        /// Kayıtlı müzik durumunu kontrol eder ve BGM'i ona göre başlatır veya susturur.
        /// </summary>
        public void ApplySavedMusicState()
        {
            bool enabled = IsMusicEnabled;

            if (musicSource != null && musicSource.clip != null)
            {
                if (enabled)
                {
                    musicSource.volume = musicVolume;
                    if (!musicSource.isPlaying)
                    {
                        musicSource.Play();
                    }
                }
                else
                {
                    musicSource.volume = 0f;
                    if (musicSource.isPlaying)
                    {
                        musicSource.Pause();
                    }
                }
            }

            UpdateSoundButtonVisual(enabled);
        }

        /// <summary>
        /// Müzik durumunu açık / kapalı olarak tersine çevirir ve PlayerPrefs'e kaydeder.
        /// </summary>
        public void ToggleMusic()
        {
            bool newState = !IsMusicEnabled;
            IsMusicEnabled = newState;

            ApplySavedMusicState();

            OnMusicStateChanged?.Invoke(newState);
            Debug.Log($"[{nameof(AudioManager)}] Müzik durumu değiştirildi ve kaydedildi: {(newState ? "AÇIK" : "KAPALI")}");
        }

        /// <summary>
        /// Müziği doğrudan açar veya kapatır.
        /// </summary>
        public void SetMusicEnabled(bool enable)
        {
            if (IsMusicEnabled == enable) return;
            IsMusicEnabled = enable;
            ApplySavedMusicState();
            OnMusicStateChanged?.Invoke(enable);
        }

        /// <summary>
        /// Buton üzerindeki ikonu müziğin açık/kapalı durumuna göre günceller.
        /// </summary>
        private void UpdateSoundButtonVisual(bool isEnabled)
        {
            if (soundButtonImage != null)
            {
                if (isEnabled && soundOnSprite != null)
                {
                    soundButtonImage.sprite = soundOnSprite;
                }
                else if (!isEnabled && soundOffSprite != null)
                {
                    soundButtonImage.sprite = soundOffSprite;
                }
            }
        }

        /// <summary>
        /// Müziğin ses seviyesini ayarlar.
        /// </summary>
        public void SetMusicVolume(float volume)
        {
            musicVolume = Mathf.Clamp01(volume);
            if (musicSource != null && IsMusicEnabled)
            {
                musicSource.volume = musicVolume;
            }
        }
    }
}
