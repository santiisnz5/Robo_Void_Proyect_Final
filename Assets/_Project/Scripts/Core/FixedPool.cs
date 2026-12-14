using System;
using System.Collections.Generic;
using UnityEngine;
namespace RobotSurvivor.Prototype
{
    // Fixed by default. Opt-in growth treats capacity as the number to prewarm.
    public sealed class FixedPool<T> where T : Component
    {
        private readonly List<T> all;
        private readonly Stack<T> available;
        private readonly HashSet<T> leased;
        private readonly Func<T> create;
        private readonly bool growOnDemand;
        public int Created => all.Count;
        public int Capacity { get; }
        public int ActiveCount => leased.Count;
        public int Misses { get; private set; }
        public FixedPool(int capacity, Func<T> factory, bool growOnDemand = false)
        {
            Capacity = capacity;
            all = new List<T>(capacity);
            available = new Stack<T>(capacity);
            leased = new HashSet<T>(capacity);
            create = factory;
            this.growOnDemand = growOnDemand;
        }
        public bool WarmOne()
        {
            if (Created >= Capacity) return false;
            T value = Create();
            value.gameObject.SetActive(false);
            available.Push(value);
            return true;
        }
        public T Rent()
        {
            T value;
            if (available.Count > 0) value = available.Pop();
            else if (growOnDemand) value = Create();
            else { Misses++; return null; }

            leased.Add(value);
            value.gameObject.SetActive(true);
            return value;
        }

        private T Create()
        {
            T value = create();
            all.Add(value);
            return value;
        }

        public void Return(T value)
        {
            if (value == null || !leased.Remove(value)) return;
            value.gameObject.SetActive(false); available.Push(value);
        }
        public void Reset()
        {
            available.Clear(); leased.Clear(); Misses = 0;
            for (int i = 0; i < Created; i++) { all[i].gameObject.SetActive(false); available.Push(all[i]); }
        }
    }
}
