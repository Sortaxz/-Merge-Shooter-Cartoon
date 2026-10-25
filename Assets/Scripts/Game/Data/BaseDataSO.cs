using UnityEngine;

namespace Game.Data
{
    public abstract class BaseDataSO<T> : ScriptableObject where T : BaseData
    {
        [SerializeField] protected T data;

        public T Data
        {
            get => data;
            set => data = value;
        }

        public void SetData(T newData)
        {
            data = newData;
        }

        /// <summary>
        /// ScriptableObject içerisindeki veriyi doğrudan referans olarak vermek yerine
        /// Clone metodunu kullanarak yeni ve bağımsız bir instance oluşturur.
        /// Böylece çalışma zamanında (runtime) can vb. veriler değiştiğinde
        /// ScriptableObject asset'inin içerisindeki şablon veri ASLA değişmez.
        /// </summary>
        public T GetClonedData()
        {
            if (data == null)
            {
                Debug.LogWarning($"{name} ScriptableObject nesnesi içerisinde veri tanımlanmamış!");
                return null;
            }

            return (T)data.Clone();
        }
    }
}
