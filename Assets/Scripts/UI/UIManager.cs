using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using Game;

namespace UI
{
    /// <summary>
    /// Manages UI screens, allowing you to open one or multiple screens and automatically close the others.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Tooltip("List of all managed UI screens.")]
        [SerializeField] private List<UIScreen> screens = new List<UIScreen>();

        private bool _isBatchUpdating;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            RefreshGamePauseState();
        }

        /// <summary>
        /// Opens a single screen by its type and closes all others.
        /// </summary>
        /// <param name="screenType">The type of the screen to open.</param>
        public void OpenScreen(ScreenType screenType)
        {
            _isBatchUpdating = true;
            foreach (var screen in screens)
            {
                if (screen == null) continue;
                if (screen.screenType == screenType)
                {
                    screen.Show();
                }
                else
                {
                    screen.Hide();
                }
            }
            _isBatchUpdating = false;
            RefreshGamePauseState();
        }

        /// <summary>
        /// Opens multiple screens by their types and closes all others.
        /// </summary>
        /// <param name="screenTypes">The types of the screens to open.</param>
        public void OpenScreens(params ScreenType[] screenTypes)
        {
            _isBatchUpdating = true;
            foreach (var screen in screens)
            {
                if (screen == null) continue;
                if (screenTypes.Contains(screen.screenType))
                {
                    screen.Show();
                }
                else
                {
                    screen.Hide();
                }
            }
            _isBatchUpdating = false;
            RefreshGamePauseState();
        }

        /// <summary>
        /// Closes a specific screen by its type.
        /// </summary>
        /// <param name="screenType">The type of the screen to close.</param>
        public void CloseScreen(ScreenType screenType)
        {
            _isBatchUpdating = true;
            foreach (var screen in screens)
            {
                if (screen == null) continue;
                if (screen.screenType == screenType)
                {
                    screen.Hide();
                }
            }
            _isBatchUpdating = false;
            RefreshGamePauseState();
        }

        /// <summary>
        /// Closes all screens.
        /// </summary>
        public void CloseAllScreens()
        {
            _isBatchUpdating = true;
            foreach (var screen in screens)
            {
                if (screen == null) continue;
                screen.Hide();
            }
            _isBatchUpdating = false;
            RefreshGamePauseState();
        }

        /// <summary>
        /// Returns true if any screen other than GamePlay and None is currently active.
        /// </summary>
        public bool HasBlockingScreenOpen()
        {
            return screens.Any(s =>
                s != null &&
                s.gameObject.activeInHierarchy &&
                IsBlockingScreen(s.screenType));
        }

        /// <summary>
        /// Checks active screens and pauses or resumes the game flow accordingly.
        /// Any active screen other than GamePlay and None pauses the game; music continues unaffected.
        /// </summary>
        public void RefreshGamePauseState()
        {
            if (_isBatchUpdating) return;

            bool hasBlockingScreen = HasBlockingScreenOpen() ||
                                     (PauseMenuController.Instance != null && PauseMenuController.Instance.IsPaused);

            if (hasBlockingScreen)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.PauseGame();
                }
                else
                {
                    Time.timeScale = 0f;
                }
            }
            else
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
        }

        private static bool IsBlockingScreen(ScreenType screenType)
        {
            return screenType != ScreenType.None && screenType != ScreenType.GamePlay;
        }

        /// <summary>
        /// Adds a screen to the manager if it's not already added (e.g. dynamically spawned).
        /// </summary>
        public void RegisterScreen(UIScreen screen)
        {
            if (!screens.Contains(screen))
            {
                screens.Add(screen);
            }
        }

        /// <summary>
        /// Removes a screen from the manager.
        /// </summary>
        public void UnregisterScreen(UIScreen screen)
        {
            if (screens.Contains(screen))
            {
                screens.Remove(screen);
            }
        }
    }
}
