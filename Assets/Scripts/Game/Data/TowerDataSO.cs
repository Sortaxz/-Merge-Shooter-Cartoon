using UnityEngine;

namespace Game.Data
{
    [CreateAssetMenu(fileName = "NewTowerData", menuName = "Game/Data/Tower Data")]
    public class TowerDataSO : BaseDataSO<TowerData>
    {
        /// <summary>
        /// Kulenin seçildiğinde kule silüetini saran dış çizgi rengi.
        /// ScriptableObject üzerinden doğrudan erişilebilir veya Inspector'dan ayarlanabilir.
        /// </summary>
        public Color SelectionOutlineColor => data != null ? data.SelectionOutlineColor : new Color(0.22f, 0.95f, 0.75f, 1f);

        /// <summary>
        /// Kulenin silüet outline opaklık (opacity) değeri (0 = görünmez, 1 = tam opak).
        /// </summary>
        public float OutlineOpacity => data != null ? data.OutlineOpacity : 0.9f;

        /// <summary>
        /// Kulenin seçim outline çizgi kalınlığı.
        /// </summary>
        public float OutlineWidth => data != null ? data.OutlineWidth : 0.035f;
    }
}
