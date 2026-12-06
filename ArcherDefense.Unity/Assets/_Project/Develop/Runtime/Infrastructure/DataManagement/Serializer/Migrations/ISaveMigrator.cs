using Newtonsoft.Json.Linq;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer.Migrations
{
    public interface ISaveMigrator
    {
        int CurrentVersion<TData>() where TData : ISaveData;
        void Migrate<TData>(JObject data, int version) where TData : ISaveData;
    }
}
