using System;
using UnityEngine;

namespace Game.Data
{
    /// <summary>
    /// Gameplay sırasında oluşturulacak Kule (Tower) objelerinin prefab, veri ve pozisyon bilgilerini tutar (Single Responsibility).
    /// </summary>
    [Serializable]
    public class TowerSpawnData : ISpawnData
    {
        [Tooltip("Kule için kullanılacak prefab nesnesi.")]
        [SerializeField] private GameObject prefab;

        [Tooltip("Kuleye ait şablon veri ScriptableObject'i.")]
        [SerializeField] private TowerDataSO dataSO;

        [Tooltip("Kulenin dünya uzayındaki veya yerel pozisyon değeri.")]
        [SerializeField] private Vector3 position;

        [Tooltip("MergeGrid üzerinde yerleşeceği slot indeksi (-1 ise otomatik olarak ilk boş slota yerleştirilir).")]
        [SerializeField] private int gridSlotIndex = -1;

        public GameObject Prefab
        {
            get => prefab;
            set => prefab = value;
        }

        public TowerDataSO DataSO
        {
            get => dataSO;
            set => dataSO = value;
        }

        public Vector3 Position
        {
            get => position;
            set => position = value;
        }

        public int GridSlotIndex
        {
            get => gridSlotIndex;
            set => gridSlotIndex = value;
        }

        public TowerSpawnData() { }

        public TowerSpawnData(GameObject prefab, TowerDataSO dataSO, Vector3 position, int gridSlotIndex = -1)
        {
            this.prefab = prefab;
            this.dataSO = dataSO;
            this.position = position;
            this.gridSlotIndex = gridSlotIndex;
        }

        /// <summary>
        /// ScriptableObject içerisindeki veriyi bağımsız yeni bir instance (kopya) olarak döner.
        /// Orijinal asset verisinin çalışma zamanında bozulmasını engeller.
        /// </summary>
        public TowerData GetClonedData()
        {
            return dataSO != null ? dataSO.GetClonedData() : null;
        }
    }
}

