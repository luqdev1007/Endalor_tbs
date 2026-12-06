namespace Endalor.Core.Common
{
    /// <summary>
    /// Команда — единственный способ изменить игровое состояние.
    /// Только сериализуемые данные: без ссылок на объекты Unity и на сервисы.
    /// </summary>
    public interface ICommand
    {
    }
}
