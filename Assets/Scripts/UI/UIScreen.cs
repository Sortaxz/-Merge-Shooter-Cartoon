using UnityEngine;
using UnityEngine.Events;

namespace UI
{
    /// <summary>
    /// Represents a single UI screen in the game.
    /// </summary>
    public class UIScreen : MonoBehaviour
    {
        [Tooltip("Type of this screen.")]
        public ScreenType screenType;

        [Header("Events")]
        [Tooltip("Fired when the screen is opened. Use this to assign button listeners, update text, or fetch data, preventing NullReferenceExceptions.")]
        public UnityEvent onScreenOpened;
        
        [Tooltip("Fired when the screen is closed. Use this to remove listeners or clean up resources.")]
        public UnityEvent onScreenClosed;

        /// <summary>
        /// Activates the screen and triggers the open event.
        /// </summary>
        public void Show()
        {
            gameObject.SetActive(true);
            onScreenOpened?.Invoke();
        }

        /// <summary>
        /// Triggers the close event and deactivates the screen.
        /// </summary>
        public void Hide()
        {
            onScreenClosed?.Invoke();
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            UIManager.Instance?.RefreshGamePauseState();
        }

        private void OnDisable()
        {
            UIManager.Instance?.RefreshGamePauseState();
        }
    }
}
