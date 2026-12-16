using System;
using System.Collections;
using System.Collections.Generic;

internal class PriorityQueue<T> : IEnumerable<T> where T : ActionInstance {
    private readonly SortedSet<T> _set;

    public PriorityQueue() {
        _set = new SortedSet<T>(new ActionInstanceComparer());
    }

    public int Count => _set.Count;

    public void Enqueue(T item) {
        _set.Add(item);
    }

    public T Dequeue() {
        if (_set.Count == 0)
            throw new InvalidOperationException("The queue is empty.");

        T min = default;
        foreach (var item in _set) {
            min = item;
            break;
        }
        _set.Remove(min);
        return min;
    }

    public T Peek() {
        if (_set.Count == 0)
            throw new InvalidOperationException("The queue is empty.");

        foreach (var item in _set)
            return item;
        return default;
    }

    public void Clear() {
        _set.Clear();
    }

    public IEnumerator<T> GetEnumerator() => _set.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private class ActionInstanceComparer : IComparer<T> {
        public int Compare(T x, T y) {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return -1;
            if (y == null) return 1;

            int cmp = y.priority.CompareTo(x.priority);//higher prio first
            if (cmp == 0)
                cmp = x.queueTime.CompareTo(y.queueTime);//lower queue time first if prio is same
            if (cmp == 0)
                cmp = x.GetHashCode().CompareTo(y.GetHashCode());
            return cmp;
        }
    }
}
