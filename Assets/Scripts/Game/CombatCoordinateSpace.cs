using UnityEngine;

namespace Game
{
    /// <summary>
    /// Farklı ekran oranlarında (9:16, 9:19.5, 9:20) ve farklı DPI/CanvasScaler ölçeklerinde
    /// kule ve düşman menzil/hız/mesafe hesaplarını tek ortak Canvas referans uzayına sabitler (B06).
    /// </summary>
    public static class CombatCoordinateSpace
    {
        /// <summary>
        /// 1080x1920 (9:16) referans ekranındaki standart koridor yüksekliği (Canvas referans birimi).
        /// </summary>
        public const float ReferenceRoadHeight = 900f;

        /// <summary>
        /// Geçerli bir oynanış koridoru sayılması için minimum yükseklik eşiği.
        /// Bu eşiğin altındaki mock/placeholder RectTransform'lar 1.0 ölçeğini kullanır.
        /// </summary>
        public const float MinValidRoadHeight = 400f;

        /// <summary>
        /// İki Transform arasındaki mesafeyi ekran çözünürlüğünden ve Canvas.scaleFactor'dan bağımsız
        /// ortak Canvas referans biriminde (reference pixels) döner.
        /// </summary>
        public static float GetDistanceInCanvasUnits(Transform a, Transform b)
        {
            if (a == null || b == null) return float.MaxValue;

            Vector2 delta = GetRelativePositionInCanvasUnits(a, b);
            return delta.magnitude;
        }

        /// <summary>
        /// Target'ın origin'e göre bağıl konumunu ortak kök Canvas referans biriminde (X, Y) döner.
        /// Kule/slot yerel ölçeğinden ve ekran DPI çarpanından tamamen bağımsızdır.
        /// </summary>
        public static Vector2 GetRelativePositionInCanvasUnits(Transform origin, Transform target)
        {
            if (origin == null || target == null) return Vector2.zero;

            RectTransform canvasRect = GetRootCanvasRect(origin) ?? GetRootCanvasRect(target);
            if (canvasRect != null)
            {
                Vector3 localOrigin = canvasRect.InverseTransformPoint(origin.position);
                Vector3 localTarget = canvasRect.InverseTransformPoint(target.position);
                return new Vector2(localTarget.x - localOrigin.x, localTarget.y - localOrigin.y);
            }

            Vector3 worldDelta = target.position - origin.position;
            return new Vector2(worldDelta.x, worldDelta.y);
        }

        /// <summary>
        /// Verilen koridorun (EnemyRoads_X) yüksekliğini 9:16 referans koridor yüksekliğine oranlar.
        /// Böylece 9:16, 9:19.5 ve 9:20 ekranlarda düşman karşılaşma süresi ve oransal ilk atış mesafesi sabit kalır.
        /// </summary>
        public static float GetRoadHeightScale(RectTransform roadRect)
        {
            if (roadRect == null) return 1f;

            float height = roadRect.rect.height;
            if (height < MinValidRoadHeight)
                return 1f;

            return Mathf.Clamp(height / ReferenceRoadHeight, 0.65f, 1.65f);
        }

        /// <summary>
        /// Belirtilen koridor indeksi için GameManager üzerindeki EnemyRoads_X yüksekliğinden ölçek çarpanı döner.
        /// </summary>
        public static float GetRoadHeightScaleForLane(int laneIndex)
        {
            if (laneIndex < 0 || GameManager.Instance == null || GameManager.Instance.EnemyRoads == null)
                return 1f;

            var roads = GameManager.Instance.EnemyRoads;
            if (laneIndex >= roads.Count || roads[laneIndex] == null)
                return 1f;

            return GetRoadHeightScale(roads[laneIndex] as RectTransform ?? roads[laneIndex].GetComponent<RectTransform>());
        }

        private static RectTransform GetRootCanvasRect(Transform t)
        {
            if (t == null) return null;
            Canvas canvas = t.GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            Canvas root = canvas.rootCanvas != null ? canvas.rootCanvas : canvas;
            return root.transform as RectTransform ?? root.GetComponent<RectTransform>();
        }
    }
}
