using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Gameplay sırasında oluşturulacak Düşman (Enemy) objelerinin prefab, veri ve spawn pozisyon bilgilerini tutar (Single Responsibility).
    /// </summary>
    [Serializable]
    public class EnemySpawnData : ISpawnData
    {
        [Tooltip("Düşman için kullanılacak prefab nesnesi.")]
        [SerializeField] private GameObject prefab;

        [Tooltip("Düşmana ait şablon veri ScriptableObject'i.")]
        [SerializeField] private EnemyDataSO dataSO;

        [Tooltip("Düşmanın doğacağı (spawn) dünya pozisyon değeri.")]
        [SerializeField] private Vector3 spawnPosition;

        [Tooltip("Düşmanın doğacağı rotasyon açısı (Euler).")]
        [SerializeField] private Vector3 spawnRotationEuler;

        [Tooltip("Düşmanın doğması için beklenecek süre / dalga gecikmesi (saniye).")]
        [SerializeField] private float spawnDelay;

        public GameObject Prefab
        {
            get => prefab;
            set => prefab = value;
        }

        public EnemyDataSO DataSO
        {
            get => dataSO;
            set => dataSO = value;
        }

        public Vector3 SpawnPosition
        {
            get => spawnPosition;
            set => spawnPosition = value;
        }

        /// <summary>
        /// ISpawnData arayüzü gereği dünya pozisyonunu döner.
        /// </summary>
        public Vector3 Position => spawnPosition;

        public Vector3 SpawnRotationEuler
        {
            get => spawnRotationEuler;
            set => spawnRotationEuler = value;
        }

        public Quaternion SpawnRotation => Quaternion.Euler(spawnRotationEuler);

        public float SpawnDelay
        {
            get => spawnDelay;
            set => spawnDelay = value;
        }

        public EnemySpawnData() { }

        public EnemySpawnData(GameObject prefab, EnemyDataSO dataSO, Vector3 spawnPosition, Vector3 spawnRotationEuler = default, float spawnDelay = 0f)
        {
            this.prefab = prefab;
            this.dataSO = dataSO;
            this.spawnPosition = spawnPosition;
            this.spawnRotationEuler = spawnRotationEuler;
            this.spawnDelay = spawnDelay;
        }

        /// <summary>
        /// ScriptableObject içerisindeki veriyi bağımsız yeni bir instance (kopya) olarak döner.
        /// Orijinal asset verisinin çalışma zamanında bozulmasını engeller.
        /// </summary>
        public EnemyData GetClonedData()
        {
            return dataSO != null ? dataSO.GetClonedData() : null;
        }
    }
}

