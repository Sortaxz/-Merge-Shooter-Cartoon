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

        public string TowerID => data != null ? data.TowerID : name;
        public string TowerName => data != null ? data.TowerName : name;
        public int Tier => data != null ? data.Tier : 1;
        public Sprite Icon => data != null ? data.Icon : null;
        public GameObject TowerPrefab => data != null ? data.TowerPrefab : null;
        public int BuyCurrency => data != null ? data.BuyCurrency : 0;
        public int UnlockLevel => data != null ? data.UnlockLevel : 1;
        public int UnlockWave => data != null ? data.UnlockWave : 1;
        public float BuyPoolWeight => data != null ? data.BuyPoolWeight : 1f;

        public bool IsUnlockedFor(int levelNumber, int waveNumber)
        {
            return data != null && data.IsUnlockedFor(levelNumber, waveNumber);
        }
    }
}
