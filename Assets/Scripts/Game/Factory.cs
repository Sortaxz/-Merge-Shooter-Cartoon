using UnityEngine;

namespace Game
{
    /// <summary>
    /// Prefab nesnelerinden generic Component türetimi yapan temel fabrika sınıfı.
    /// Prefab üzerinde beklenen bileşen bulunamazsa sahnede artık (dangling) nesne kalmasını engeller.
    /// </summary>
    public class Factory<T> where T : Component
    {
        public T Create(GameObject prefab)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(Factory<T>)}] Create çağrıldı ancak prefab null!");
                return null;
            }

            GameObject instance = Object.Instantiate(prefab);
            return ValidateAndGetComponent(instance, prefab.name);
        }

        public T Create(GameObject prefab, Transform parent)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(Factory<T>)}] Create çağrıldı ancak prefab null!");
                return null;
            }

            GameObject instance = Object.Instantiate(prefab, parent);
            return ValidateAndGetComponent(instance, prefab.name);
        }

        public T Create(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[{nameof(Factory<T>)}] Create çağrıldı ancak prefab null!");
                return null;
            }

            GameObject instance = Object.Instantiate(prefab, position, rotation, parent);
            return ValidateAndGetComponent(instance, prefab.name);
        }

        private T ValidateAndGetComponent(GameObject instance, string prefabName)
        {
            T component = instance.GetComponent<T>();
            if (component == null)
            {
                Debug.LogError($"[{nameof(Factory<T>)}] '{prefabName}' prefab nesnesi üzerinde '{typeof(T).Name}' bileşeni bulunamadı! Oluşturulan artık GameObject yok ediliyor.");
                Object.Destroy(instance);
                return null;
            }
            return component;
        }
    }
}
