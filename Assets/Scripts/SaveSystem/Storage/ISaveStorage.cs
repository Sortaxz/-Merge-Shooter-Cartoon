using System.Threading.Tasks;

namespace SaveSystem.Storage
{
    public interface ISaveStorage
    {
        Task WriteAsync(string saveName, string content);
        Task<string> ReadAsync(string saveName);
        void Write(string saveName, string content);
        string Read(string saveName);
        bool Exists(string saveName);
        void Delete(string saveName);
    }
}
