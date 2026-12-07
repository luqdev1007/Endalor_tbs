using System;
using System.Collections.Generic;
using Endalor.Core.Common;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Реализация IEventBus для вида: синхронная доставка подписчикам в порядке подписки.
    /// Словарь — только для поиска списка по типу; порядок доставки задаёт список.
    /// </summary>
    public sealed class UnityEventBus : IEventBus
    {
        private readonly Dictionary<Type, List<Delegate>> _handlers = new Dictionary<Type, List<Delegate>>();

        public void Publish<TEvent>(TEvent evt)
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out List<Delegate> handlers))
                return;

            // Копия: подписчик может отписаться во время доставки.
            Delegate[] snapshot = handlers.ToArray();

            foreach (Delegate handler in snapshot)
                ((Action<TEvent>)handler)(evt);
        }

        public IDisposable Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (!_handlers.TryGetValue(typeof(TEvent), out List<Delegate> handlers))
            {
                handlers = new List<Delegate>();
                _handlers.Add(typeof(TEvent), handlers);
            }

            handlers.Add(handler);
            return new Subscription(() => handlers.Remove(handler));
        }

        private sealed class Subscription : IDisposable
        {
            private Action _unsubscribe;

            public Subscription(Action unsubscribe) => _unsubscribe = unsubscribe;

            public void Dispose()
            {
                _unsubscribe?.Invoke();
                _unsubscribe = null;
            }
        }
    }
}
