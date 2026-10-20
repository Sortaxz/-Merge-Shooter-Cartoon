using UnityEngine;

namespace Game
{
    public class Factory<T> where T : Component
    {
        // GameObject prefab alıp sahnede oluşturur ve içindeki T tipindeki bileşeni döner
        public T Create(GameObject prefab)
        {
            GameObject instance = Object.Instantiate(prefab);
            return instance.GetComponent<T>();
        }

        public T Create(GameObject prefab, Transform parent)
        {
            GameObject instance = Object.Instantiate(prefab, parent);
            return instance.GetComponent<T>();
        }
    }
}
