using System.Collections.Generic;
using System.Linq;
using Endalor.Core.Common;

namespace Endalor.Core.Tests.Support
{
    /// <summary>Шина событий для тестов: запоминает все опубликованные события по порядку.</summary>
    internal sealed class RecordingEventBus : IEventBus
    {
        private readonly List<object> _events = new List<object>();

        public IReadOnlyList<object> Events => _events;

        public void Publish<TEvent>(TEvent evt) => _events.Add(evt);

        public List<TEvent> OfType<TEvent>() => _events.OfType<TEvent>().ToList();

        public void Clear() => _events.Clear();
    }
}
