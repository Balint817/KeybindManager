using System.Collections.Generic;

namespace KeybindManager
{
    public static class Extensions
    {
        public static DistinctList<T> ToOrderedCollection<T>(this IEnumerable<T> collection)
        {
            return new DistinctList<T>(collection);
        }
    }
}
