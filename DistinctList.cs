using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace KeybindManager
{
    /// <summary>A list that refuses duplicates and keeps insertion order.</summary>
    public class DistinctList<T> : IReadOnlyList<T>
    {
        private readonly List<T> _list = new List<T>();
        private readonly HashSet<T> _set = new HashSet<T>();

        public DistinctList() { }

        internal DistinctList(IEnumerable<T> values)
        {
            if (values == null) return;
            foreach (var item in values)
            {
                Add(item);
            }
        }

        public T this[int index] => _list[index];

        public int Count => _list.Count;

        /// <returns>False if the item was already in the list.</returns>
        public bool Add(T item)
        {
            if (!_set.Add(item)) return false;
            _list.Add(item);
            return true;
        }

        /// <returns>False if the item was already in the list.</returns>
        public bool Insert(int index, T item)
        {
            if (index < 0 || index > _list.Count) throw new ArgumentOutOfRangeException(nameof(index));
            if (!_set.Add(item)) return false;
            _list.Insert(index, item);
            return true;
        }

        public void Switch(int index1, int index2)
        {
            if (index1 < 0 || index1 >= _list.Count) throw new ArgumentOutOfRangeException(nameof(index1));
            if (index2 < 0 || index2 >= _list.Count) throw new ArgumentOutOfRangeException(nameof(index2));
            if (index1 == index2) return;

            (_list[index1], _list[index2]) = (_list[index2], _list[index1]);
        }

        public void Clear()
        {
            _set.Clear();
            _list.Clear();
        }

        public bool Contains(T item) => _set.Contains(item);

        public void CopyTo(T[] array, int arrayIndex = 0) => _list.CopyTo(array, arrayIndex);

        public bool Remove(T item)
        {
            if (!_set.Remove(item)) return false;
            _list.Remove(item);
            return true;
        }

        public int IndexOf(T item) => _list.IndexOf(item);

        public void RemoveAt(int index)
        {
            var item = _list[index];
            _list.RemoveAt(index);
            _set.Remove(item);
        }

        private void RangeChecks(int index, int count)
        {
            if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (index + count > _list.Count)
            {
                throw new ArgumentException($"{nameof(index)} and {nameof(count)} do not denote a valid range of elements");
            }
        }

        public IEnumerable<T> GetRange(int index, int count)
        {
            RangeChecks(index, count);
            return _list.GetRange(index, count);
        }

        public void RemoveRange(int index, int count)
        {
            RangeChecks(index, count);
            for (int i = index; i < index + count; i++)
            {
                _set.Remove(_list[i]);
            }
            _list.RemoveRange(index, count);
        }

        public ReadOnlyCollection<T> AsReadOnly() => _list.AsReadOnly();

        public void Sort() => _list.Sort();
        public void Sort(IComparer<T> comparer) => _list.Sort(comparer);
        public void Sort(Comparison<T> comparer) => _list.Sort(comparer);
        public void Sort(int index, int count, IComparer<T> comparer) => _list.Sort(index, count, comparer);

        public IEnumerator<T> GetEnumerator() => _list.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _list.GetEnumerator();
    }
}
