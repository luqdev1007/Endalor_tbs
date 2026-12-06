using System;
using _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer.Migrations;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer
{
    public sealed class JsonSaveSerializer : ISaveSerializer
    {
        private readonly ISaveMigrator _migrator;
        private readonly JsonSerializerSettings _settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
        };

        public JsonSaveSerializer(ISaveMigrator migrator) => _migrator = migrator;

        public string Serialize<TData>(TData data) where TData : ISaveData
        {
            SaveFile file = new SaveFile
            {
                Version = _migrator.CurrentVersion<TData>(),
                Data = JObject.FromObject(data, JsonSerializer.Create(_settings)),
            };

            return JsonConvert.SerializeObject(file, _settings);
        }

        public TData Deserialize<TData>(string content) where TData : ISaveData
        {
            SaveFile file = JsonConvert.DeserializeObject<SaveFile>(content, _settings);

            if (file?.Version == null || file.Data == null)
                throw new FormatException("Save has no version or data.");

            int version = file.Version.Value;

            try
            {
                _migrator.Migrate<TData>(file.Data, version);

                return file.Data.ToObject<TData>(JsonSerializer.Create(_settings));
            }
            catch (Exception exception) when (exception is not IncompatibleSaveException)
            {
                throw new IncompatibleSaveException(
                    $"Save '{typeof(TData).Name}' of version {version} can not be read by this build.", exception);
            }
        }

        private sealed class SaveFile
        {
            public int? Version;
            public JObject Data;
        }
    }
}
