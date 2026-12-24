using System;
using System.Collections.Generic;

namespace GanimiKava.Core
{
    /// <summary>Typed publish/subscribe so sound, analytics and UI do not depend on gameplay classes.</summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public void Subscribe<T>(Action<T> handler)
        {
            handlers.TryGetValue(typeof(T), out var existing);
            handlers[typeof(T)] = Delegate.Combine(existing, handler);
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            if (!handlers.TryGetValue(typeof(T), out var existing)) return;
            var rest = Delegate.Remove(existing, handler);
            if (rest == null) handlers.Remove(typeof(T));
            else handlers[typeof(T)] = rest;
        }

        public void Publish<T>(T message)
        {
            if (handlers.TryGetValue(typeof(T), out var existing)) ((Action<T>)existing)(message);
        }
    }
}
