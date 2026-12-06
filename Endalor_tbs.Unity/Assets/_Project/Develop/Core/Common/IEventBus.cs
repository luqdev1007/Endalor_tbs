namespace Endalor.Core.Common
{
    /// <summary>
    /// Шина событий ядра. Ядро только публикует; подписка и доставка — забота реализации снаружи (View, тесты).
    /// </summary>
    public interface IEventBus
    {
        void Publish<TEvent>(TEvent evt);
    }
}
