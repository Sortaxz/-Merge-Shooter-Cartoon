using System.Collections.Generic;
using UnityEngine;
using Game.Data;

namespace Game
{
    public class GameFactory
    {
        private Factory<Tower> _towerFactory;
        private Factory<Enemy> _enemyFactory;
        private Transform _mergeGridTransform;

        public Transform MergeGridTransform
        {
            get
            {
                if (_mergeGridTransform == null)
                {
                    GameObject gridObj = GameObject.Find("MergeGrid");
                    if (gridObj != null)
                    {
                        _mergeGridTransform = gridObj.transform;
                    }
                }
                return _mergeGridTransform;
            }
            set => _mergeGridTransform = value;
        }

        public GameFactory(Transform mergeGrid = null)
        {
            _towerFactory = new Factory<Tower>();
            _enemyFactory = new Factory<Enemy>();
            _mergeGridTransform = mergeGrid;
        }

        /// <summary>
        /// MergeGrid hiyerarşisi altındaki tüm slotları sırasıyla tarar ve içinde kule olmayan ilk boş slotu döner.
        /// </summary>
        public Transform GetEmptyGridSlot()
        {
            Transform grid = MergeGridTransform;
            if (grid == null)
            {
                Debug.LogWarning("MergeGrid objesi sahnede bulunamadı!");
                return null;
            }

            // MergeGrid altındaki tüm Transform'ları al
            Transform[] allChildren = grid.GetComponentsInChildren<Transform>(true);
            List<Transform> candidateSlots = new List<Transform>();

            // Öncelikli olarak isminde "Slot" geçen objeleri topla
            foreach (Transform t in allChildren)
            {
                if (t == grid) continue;
                if (t.name.IndexOf("Slot", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    candidateSlots.Add(t);
                }
            }

            // İsmi "Slot" olan bulunamazsa, UI container (Row, Content vb.) olmayan leaf nesneleri topla
            if (candidateSlots.Count == 0)
            {
                foreach (Transform t in allChildren)
                {
                    if (t == grid) continue;
                    if (t.GetComponent<UnityEngine.UI.LayoutGroup>() == null &&
                        t.GetComponent<UnityEngine.UI.ScrollRect>() == null &&
                        !t.name.Equals("Viewport", System.StringComparison.OrdinalIgnoreCase) &&
                        !t.name.Equals("Content", System.StringComparison.OrdinalIgnoreCase))
                    {
                        candidateSlots.Add(t);
                    }
                }
            }

            // Boş olan ilk slotu bul
            foreach (Transform slot in candidateSlots)
            {
                if (IsSlotEmpty(slot))
                {
                    return slot;
                }
            }

            return null;
        }

        private bool IsSlotEmpty(Transform slot)
        {
            if (slot == null) return false;

            // Slot içinde zaten bir Tower bileşeni varsa doludur
            if (slot.GetComponentInChildren<Tower>() != null)
                return false;

            // Slotun çocuğu yoksa direkt boştur
            if (slot.childCount == 0)
                return true;

            // Eğer çocuğu var ama Tower değilse (seçim çerçevesi, efekt vb.) yine de kule için boş kabul edilebilir
            return true;
        }

        public Tower CreateTower(GameObject prefab, Transform targetSlot = null)
        {
            return CreateTower(prefab, null, targetSlot);
        }

        public Tower CreateTower(GameObject prefab, TowerDataSO dataSO, Transform targetSlot = null)
        {
            if (prefab == null)
            {
                Debug.LogWarning("CreateTower çağrıldı ancak prefab null!");
                return null;
            }

            Transform slot = targetSlot != null ? targetSlot : GetEmptyGridSlot();

            if (slot == null)
            {
                Debug.LogWarning("MergeGrid üzerinde boş slot bulunamadı! Kule oluşturulamadı.");
                return null;
            }

            Tower tower = _towerFactory.Create(prefab, slot);

            if (tower != null)
            {
                // Slot içine tam oturması için pozisyon ve ölçek ayarları
                RectTransform rect = tower.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchoredPosition = Vector2.zero;
                    rect.localPosition = Vector3.zero;
                    rect.localRotation = Quaternion.identity;
                    rect.localScale = Vector3.one;
                }
                else
                {
                    tower.transform.localPosition = Vector3.zero;
                    tower.transform.localRotation = Quaternion.identity;
                    tower.transform.localScale = Vector3.one;
                }

                if (dataSO != null)
                {
                    // ScriptableObject'ten klonlanmış yepyeni bir data instance'ı verilir
                    tower.Initialize(dataSO.GetClonedData());
                }
            }

            return tower;
        }

        public Enemy CreateEnemy(GameObject prefab)
        {
            return _enemyFactory.Create(prefab);
        }

        public Enemy CreateEnemy(GameObject prefab, EnemyDataSO dataSO)
        {
            Enemy enemy = _enemyFactory.Create(prefab);
            if (enemy != null && dataSO != null)
            {
                // ScriptableObject'ten klonlanmış yepyeni bir data instance'ı verilir
                enemy.Initialize(dataSO.GetClonedData());
            }
            return enemy;
        }
    }
}
