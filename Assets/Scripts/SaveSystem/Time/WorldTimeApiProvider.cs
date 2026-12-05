using System;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json.Linq;

namespace SaveSystem.Time
{
    public class WorldTimeApiProvider : ITimeProvider
    {
        private const string TimeApiUrl = "https://timeapi.io/api/Time/current/zone?timeZone=UTC";
        private const int RequestTimeoutSeconds = 3;

        public async Task<DateTime> GetCurrentUtcTimeAsync()
        {
            using (UnityWebRequest request = UnityWebRequest.Get(TimeApiUrl))
            {
                request.timeout = RequestTimeoutSeconds;
                var operation = request.SendWebRequest();

                while (!operation.isDone)
                {
                    await Task.Yield();
                }

                if (request.result == UnityWebRequest.Result.ConnectionError || 
                    request.result == UnityWebRequest.Result.ProtocolError)
                {
                    Debug.LogWarning($"[SaveSystem] İnternetten zaman alınamadı (Offline). Fallback olarak cihaz zamanı kullanılıyor. Hata: {request.error}");
                    // Fallback to local UTC time if offline
                    return DateTime.UtcNow;
                }

                try
                {
                    string json = request.downloadHandler.text;
                    JObject data = JObject.Parse(json);
                    
                    if (data.TryGetValue("dateTime", out JToken timeToken))
                    {
                        if (DateTime.TryParse(
                                timeToken.ToString(),
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                                out DateTime utcTime))
                        {
                            return utcTime;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveSystem] İnternet zamanı dönüştürülemedi. Cihaz saati kullanılıyor. Hata: {ex.Message}");
                }

                return DateTime.UtcNow;
            }
        }
    }
}
