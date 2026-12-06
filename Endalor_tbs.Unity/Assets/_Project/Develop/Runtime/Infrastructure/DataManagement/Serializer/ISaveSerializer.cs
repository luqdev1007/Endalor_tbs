namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Serializer
{
    public interface ISaveSerializer
    {
        string Serialize<TData>(TData data) where TData : ISaveData;
        TData Deserialize<TData>(string content) where TData : ISaveData;
    }
}
