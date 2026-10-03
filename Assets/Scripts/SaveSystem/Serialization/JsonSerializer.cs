using Newtonsoft.Json;

namespace SaveSystem.Serialization
{
    public class JsonSerializer : ISerializer
    {
        private readonly JsonSerializerSettings _settings;

        public JsonSerializer()
        {
            _settings = new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                NullValueHandling = NullValueHandling.Ignore,
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                TypeNameHandling = TypeNameHandling.Auto
            };
        }

        public T Deserialize<T>(string serializedData)
        {
            if (string.IsNullOrEmpty(serializedData))
                return default;
                
            return JsonConvert.DeserializeObject<T>(serializedData, _settings);
        }

        public string Serialize<T>(T data)
        {
            if (data == null)
                return string.Empty;

            return JsonConvert.SerializeObject(data, _settings);
        }
    }
}
