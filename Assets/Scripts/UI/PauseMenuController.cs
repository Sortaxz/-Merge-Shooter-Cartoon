using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Game;
using Authentication.Managers;

namespace UI
{
    /// <summary>
    /// Oyun içi duraklatma (Pause) ekranını, oyun akışı duraklatma/devam ettirme döngüsünü
    /// ve hesap silme (Firebase + yerel kayıt + PlayerPrefs) akışını yöneten kontrolcü.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        public static PauseMenuController Instance { get; private set; }

        [Header("UI Referansları")]
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button linkAccountButton;
        [SerializeField] private TextMeshProUGUI linkAccountButtonText;
        [SerializeField] private Button deleteAccountButton;
        [SerializeField] private TextMeshProUGUI accountInfoText;

        [Header("Hesap Silme Onay Paneli")]
        [SerializeField] private GameObject confirmDeletePanel;
        [SerializeField] private Button confirmDeleteYesButton;
        [SerializeField] private Button confirmDeleteCancelButton;
        [SerializeField] private TextMeshProUGUI deleteStatusText;

        public bool IsPaused => _isPaused;
        public bool IsDeletingAccount => _isDeletingAccount;

        public GameObject PausePanel => pausePanel;
        public GameObject ConfirmDeletePanel => confirmDeletePanel;
        public Button PauseButton => pauseButton;
        public Button ResumeButton => resumeButton;
        public Button DeleteAccountButton => deleteAccountButton;
        public Button ConfirmDeleteYesButton => confirmDeleteYesButton;

        public static event Action OnPauseOpened;
        public static event Action OnPauseClosed;
        public static event Action OnAccountDeleted;

        private bool _isPaused = false;
        private bool _isDeletingAccount = false;

        /// <summary>
        /// Testlerde hesap silme işlemini deterministik doğrulamak için isteğe bağlı kanca.
        /// </summary>
        public Func<Task<bool>> DeleteAccountOverride { get; set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            if (confirmDeletePanel != null)
            {
                confirmDeletePanel.SetActive(false);
            }
        }

        private void Start()
        {
            WireButtons();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            UnwireButtons();
        }

        public void SetReferences(
            Button pauseBtn,
            GameObject panel,
            Button resumeBtn,
            Button closeBtn,
            Button restartBtn,
            Button deleteBtn,
            TextMeshProUGUI accInfoText,
            GameObject confirmPanel,
            Button confirmYesBtn,
            Button confirmCancelBtn,
            TextMeshProUGUI statusText)
        {
            UnwireButtons();
            pauseButton = pauseBtn;
            pausePanel = panel;
            resumeButton = resumeBtn;
            closeButton = closeBtn;
            restartButton = restartBtn;
            deleteAccountButton = deleteBtn;
            accountInfoText = accInfoText;
            confirmDeletePanel = confirmPanel;
            confirmDeleteYesButton = confirmYesBtn;
            confirmDeleteCancelButton = confirmCancelBtn;
            deleteStatusText = statusText;
            WireButtons();
        }

        public void WireButtons()
        {
            UnwireButtons();

            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.AddListener(ClosePause);
            if (closeButton != null) closeButton.onClick.AddListener(ClosePause);
            if (restartButton != null) restartButton.onClick.AddListener(RestartLevelFromPause);
            if (linkAccountButton != null) linkAccountButton.onClick.AddListener(OpenAccountLinkingFromPause);
            if (deleteAccountButton != null) deleteAccountButton.onClick.AddListener(OpenDeleteConfirmation);
            if (confirmDeleteYesButton != null) confirmDeleteYesButton.onClick.AddListener(OnConfirmDeleteClicked);
            if (confirmDeleteCancelButton != null) confirmDeleteCancelButton.onClick.AddListener(CloseDeleteConfirmation);
        }

        private void UnwireButtons()
        {
            if (pauseButton != null) pauseButton.onClick.RemoveListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.RemoveListener(ClosePause);
            if (closeButton != null) closeButton.onClick.RemoveListener(ClosePause);
            if (restartButton != null) restartButton.onClick.RemoveListener(RestartLevelFromPause);
            if (linkAccountButton != null) linkAccountButton.onClick.RemoveListener(OpenAccountLinkingFromPause);
            if (deleteAccountButton != null) deleteAccountButton.onClick.RemoveListener(OpenDeleteConfirmation);
            if (confirmDeleteYesButton != null) confirmDeleteYesButton.onClick.RemoveListener(OnConfirmDeleteClicked);
            if (confirmDeleteCancelButton != null) confirmDeleteCancelButton.onClick.RemoveListener(CloseDeleteConfirmation);
        }

        public void TogglePause()
        {
            if (_isPaused)
            {
                ClosePause();
            }
            else
            {
                OpenPause();
            }
        }

        /// <summary>
        /// Pause ekranını açar ve oyun akışını duraklatır.
        /// </summary>
        public void OpenPause()
        {
            if (_isDeletingAccount) return;

            _isPaused = true;

            if (confirmDeletePanel != null)
            {
                confirmDeletePanel.SetActive(false);
            }

            if (deleteStatusText != null)
            {
                deleteStatusText.text = string.Empty;
            }

            RefreshAccountInfoLabel();
            RefreshLinkAccountOption();

            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
                pausePanel.transform.SetAsLastSibling();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.PauseGame();
            }
            else
            {
                Time.timeScale = 0f;
            }

            OnPauseOpened?.Invoke();
        }

        /// <summary>
        /// Pause ekranını kapatır ve başka engelleyici ekran yoksa oyun akışını kaldığı yerden devam ettirir.
        /// </summary>
        public void ClosePause()
        {
            if (_isDeletingAccount) return;

            _isPaused = false;

            if (confirmDeletePanel != null)
            {
                confirmDeletePanel.SetActive(false);
            }

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            bool shopOpen = ActionAreaController.Instance != null &&
                            ActionAreaController.Instance.ShoppingWindow != null &&
                            ActionAreaController.Instance.ShoppingWindow.activeInHierarchy;

            if (UIManager.Instance != null && UIManager.Instance.HasBlockingScreenOpen())
            {
                UIManager.Instance.RefreshGamePauseState();
            }
            else if (!shopOpen)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.ResumeGame();
                }
                else
                {
                    Time.timeScale = 1f;
                }
            }

            OnPauseClosed?.Invoke();
        }

        public void RestartLevelFromPause()
        {
            if (_isDeletingAccount) return;

            ClosePause();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
        }

        /// <summary>
        /// Misafir oturumundaki oyuncunun Pause üzerinden sosyal hesap bağlamasını (ödüllü: +50 Elmas) başlatır.
        /// </summary>
        public void OpenAccountLinkingFromPause()
        {
            if (_isDeletingAccount) return;

            ClosePause();

            var authUi = FindAnyObjectByType<Authentication.UI.AuthenticationUIController>(FindObjectsInactive.Include);
            if (authUi != null)
            {
                authUi.OpenForAccountLinking();
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenScreen(ScreenType.SignIn);
            }
        }

        private void RefreshLinkAccountOption()
        {
            if (linkAccountButton == null) return;

            bool isGuest = AuthenticationManager.Instance == null || AuthenticationManager.Instance.IsGuestSession();
            linkAccountButton.gameObject.SetActive(isGuest);

            if (isGuest && linkAccountButtonText != null)
            {
                bool rewardClaimed = AuthenticationManager.HasClaimedAccountLinkReward();
                int highestLevel = SaveSystem.SaveManager.Instance?.CurrentPlayerData?.HighestUnlockedLevel ?? 1;
                if (!rewardClaimed && highestLevel >= 3)
                {
                    linkAccountButtonText.text = $"Hesabı Bağla (+{AuthenticationManager.AccountLinkGemReward} Elmas!)";
                }
                else if (!rewardClaimed)
                {
                    linkAccountButtonText.text = $"Hesabı Bağla (+{AuthenticationManager.AccountLinkGemReward} Elmas)";
                }
                else
                {
                    linkAccountButtonText.text = "Hesabı Bağla";
                }
            }
        }

        public void OpenDeleteConfirmation()
        {
            if (_isDeletingAccount) return;

            if (deleteStatusText != null)
            {
                deleteStatusText.text = "Hesabınız, bulut ve yerel tüm ilerlemeniz kalıcı olarak silinecek. Emin misiniz?";
            }

            if (confirmDeletePanel != null)
            {
                confirmDeletePanel.SetActive(true);
                confirmDeletePanel.transform.SetAsLastSibling();
            }
        }

        public void CloseDeleteConfirmation()
        {
            if (_isDeletingAccount) return;

            if (confirmDeletePanel != null)
            {
                confirmDeletePanel.SetActive(false);
            }
        }

        private async void OnConfirmDeleteClicked()
        {
            await DeleteAccountAndResetAsync();
        }

        /// <summary>
        /// Hesabı ve tüm ilgili verileri (Firebase Auth, Firebase Realtime Database, yerel disk kayıtları, PlayerPrefs)
        /// temizleyip oyuncuyu giriş ekranına döndürür.
        /// </summary>
        public async Task<bool> DeleteAccountAndResetAsync()
        {
            if (_isDeletingAccount) return false;

            _isDeletingAccount = true;
            SetConfirmationButtonsInteractable(false);

            if (deleteStatusText != null)
            {
                deleteStatusText.text = "Hesap ve tüm veriler siliniyor...";
            }

            bool success = false;
            try
            {
                if (DeleteAccountOverride != null)
                {
                    success = await DeleteAccountOverride();
                }
                else
                {
                    var auth = AuthenticationManager.EnsureInstance();
                    success = await auth.DeleteAccountAsync();
                }

                // Ek garanti: sahne bazlı oyun verisi ve yerel oturum tercihleri de sıfırlansın
                AuthenticationManager.ClearSavedSession();

                _isPaused = false;

                if (confirmDeletePanel != null)
                {
                    confirmDeletePanel.SetActive(false);
                }

                if (pausePanel != null)
                {
                    pausePanel.SetActive(false);
                }

                OnAccountDeleted?.Invoke();

                if (UIManager.Instance != null)
                {
                    UIManager.Instance.OpenScreen(ScreenType.SignIn);
                }
                else if (GameManager.Instance != null)
                {
                    GameManager.Instance.PauseGame();
                }

                return success;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PauseMenuController] Hesap silme sırasında hata: {ex.Message}");
                if (deleteStatusText != null)
                {
                    deleteStatusText.text = "Silme sırasında bir hata oluştu. Lütfen tekrar deneyin.";
                }
                return false;
            }
            finally
            {
                _isDeletingAccount = false;
                SetConfirmationButtonsInteractable(true);
            }
        }

        private void SetConfirmationButtonsInteractable(bool interactable)
        {
            if (confirmDeleteYesButton != null) confirmDeleteYesButton.interactable = interactable;
            if (confirmDeleteCancelButton != null) confirmDeleteCancelButton.interactable = interactable;
            if (resumeButton != null) resumeButton.interactable = interactable;
            if (deleteAccountButton != null) deleteAccountButton.interactable = interactable;
            if (closeButton != null) closeButton.interactable = interactable;
            if (restartButton != null) restartButton.interactable = interactable;
        }

        private void RefreshAccountInfoLabel()
        {
            if (accountInfoText == null) return;

            string uid = AuthenticationManager.Instance != null ? AuthenticationManager.Instance.PlayerId : string.Empty;
            if (string.IsNullOrEmpty(uid))
            {
                accountInfoText.text = "Hesap: Yerel Oturum";
            }
            else if (uid.Length > 14)
            {
                accountInfoText.text = $"Hesap: {uid.Substring(0, 14)}...";
            }
            else
            {
                accountInfoText.text = $"Hesap: {uid}";
            }
        }
    }
}
