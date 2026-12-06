using System;
using Newtonsoft.Json.Linq;

namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer.Migrations
{
    public interface ISaveMigration
    {
        Type DataType { get; }
        int FromVersion { get; }
        void Migrate(JObject data);
    }
}
