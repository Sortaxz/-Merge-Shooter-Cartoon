using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Sahnede spawn edilecek varlıklar (Entity) için ortak temel veri kontratı (Interface Segregation).
    /// </summary>
    public interface ISpawnData
    {
        /// <summary>
        /// Üretilecek nesnenin prefab referansı.
        /// </summary>
        GameObject Prefab { get; }

        /// <summary>
        /// Nesnenin dünya veya yerel uzaydaki pozisyon değeri.
        /// </summary>
        Vector3 Position { get; }
    }
}

