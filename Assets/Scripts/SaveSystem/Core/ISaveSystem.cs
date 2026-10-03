using System.Threading.Tasks;

namespace SaveSystem.Core
{
    public interface ISaveSystem
    {
        Task<T> LoadAsync<T>(string saveName = null) where T : class, new();
        Task<bool> SaveAsync<T>(T data, string saveName = null) where T : class;
        T Load<T>(string saveName = null) where T : class, new();
        bool Save<T>(T data, string saveName = null) where T : class;
        bool Delete(string saveName);
        bool Exists(string saveName);
    }
}
