namespace _Project.Develop.Runtime.Infrastructure.DataManagement.Keys
{
    public interface ISaveKeyProvider
    {
        string KeyFor<TData>() where TData : ISaveData;
    }
}
