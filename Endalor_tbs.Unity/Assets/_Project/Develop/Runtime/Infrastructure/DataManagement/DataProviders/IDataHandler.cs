namespace _Project.Develop.Runtime.Infrastructure.DataManagement.DataProviders
{
    public interface IDataHandler<TData> where TData : ISaveData
    {
        void ReadFrom(TData data);
        void WriteTo(TData data);
    }
}
