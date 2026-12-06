using System.Threading.Tasks;

namespace SaveSystem.Cloud
{
    public interface ICloudSyncService
    {
        Task<bool> UploadSaveAsync(string userId, string saveName, string encryptedContent);
        Task<string> DownloadSaveAsync(string userId, string saveName);
        Task<bool> DeleteUserAccountDataAsync(string userId);
    }
}
