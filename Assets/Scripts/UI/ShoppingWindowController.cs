using System;
using UnityEngine;
using Game;

namespace UI
{
    /// <summary>
    /// ShoppingWindow paneline eklenerek ekran açıldığında oyun akışını (Game Flow) durdurur,
    /// kapandığında ise oyun akışının kaldığı yerden devam etmesini sağlar.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShoppingWindowController : MonoBehaviour
    {
        public static event Action OnShopOpened;
        public static event Action OnShopClosed;

        private void OnEnable()
        {
            // Oyun akışını durdur
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PauseGame();
            }
            else
            {
                Time.timeScale = 0f;
            }

            OnShopOpened?.Invoke();
            Debug.Log($"[{nameof(ShoppingWindowController)}] ShoppingWindow açıldı -> Oyun akışı durduruldu (Time.timeScale = {Time.timeScale}).");
        }

        private void OnDisable()
        {
            // Oyun akışını kaldığı yerden devam ettir
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeGame();
            }
            else
            {
                Time.timeScale = 1f;
            }

            OnShopClosed?.Invoke();
            Debug.Log($"[{nameof(ShoppingWindowController)}] ShoppingWindow kapatıldı -> Oyun akışı devam ediyor (Time.timeScale = {Time.timeScale}).");
        }
    }
}
