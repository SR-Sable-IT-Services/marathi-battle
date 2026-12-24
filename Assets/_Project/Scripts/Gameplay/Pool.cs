using System;
using System.Collections.Generic;

namespace GanimiKava.Gameplay
{
    /// <summary>Reuses objects so arrows and effects do not allocate during a fight.</summary>
    public sealed class Pool<T> where T : class
    {
        private readonly Stack<T> free = new Stack<T>();
        private readonly Func<T> create;

        public Pool(Func<T> create) { this.create = create; }

        public T Get() => free.Count > 0 ? free.Pop() : create();

        public void Return(T item)
        {
            if (!free.Contains(item)) free.Push(item);
        }
    }
}
