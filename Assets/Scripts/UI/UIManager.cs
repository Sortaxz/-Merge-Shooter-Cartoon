using System.Collections.Generic;
using UnityEngine;
using System.Linq;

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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        /// <summary>
        /// Opens a single screen by its type and closes all others.
        /// </summary>
        /// <param name="screenType">The type of the screen to open.</param>
        public void OpenScreen(ScreenType screenType)
        {
            foreach (var screen in screens)
            {
                if (screen.screenType == screenType)
                {
                    screen.Show();
                }
                else
                {
                    screen.Hide();
                }
            }
        }

        /// <summary>
        /// Opens multiple screens by their types and closes all others.
        /// </summary>
        /// <param name="screenTypes">The types of the screens to open.</param>
        public void OpenScreens(params ScreenType[] screenTypes)
        {
            foreach (var screen in screens)
            {
                if (screenTypes.Contains(screen.screenType))
                {
                    screen.Show();
                }
                else
                {
                    screen.Hide();
                }
            }
        }

        /// <summary>
        /// Closes a specific screen by its type.
        /// </summary>
        /// <param name="screenType">The type of the screen to close.</param>
        public void CloseScreen(ScreenType screenType)
        {
            foreach (var screen in screens)
            {
                if (screen.screenType == screenType)
                {
                    screen.Hide();
                }
            }
        }

        /// <summary>
        /// Closes all screens.
        /// </summary>
        public void CloseAllScreens()
        {
            foreach (var screen in screens)
            {
                screen.Hide();
            }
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
