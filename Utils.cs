using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KeybindManager
{
    public static class Utils
    {
        public static Dictionary<string, T> GetNameValuePairs<T>() where T : struct, Enum
        {
            return Enum.GetNames<T>().ToDictionary(x => x, x => Enum.Parse<T>(x, false));
        }

        public static Dictionary<T, string[]> GetValuesAndNames<T>() where T : struct, Enum
        {
            return Enum.GetNames<T>().GroupBy(x => Enum.Parse<T>(x, false)).ToDictionary(x => x.Key, x => x.ToArray());
        }

        /// <summary>The numbers from start to end. The two may be given in either order.</summary>
        public static IEnumerable<int> Range(int start, int end, bool inclusive = true)
        {
            if (end < start)
            {
                (start, end) = (end, start);
            }
            if (inclusive)
            {
                end++;
            }
            return Enumerable.Range(start, end - start);
        }

        public static readonly KeyCode MaxKeyCode = Enum.GetValues<KeyCode>().Max();
        public static readonly SpecialKeyType MinIndexedSpecialKey = Enum.GetValues<SpecialKeyType>().Min();
        public static readonly SpecialKeyType MinExactSpecialKey = Enum.GetValues<SpecialKeyType>().Where(x => (int)x >= 1000000).Min();
        public static readonly SpecialKeyType MaxSpecialKey = Enum.GetValues<SpecialKeyType>().Max();
        public static readonly string UnknownKey = "Unknown";
        public static readonly string UnknownKeyLower = UnknownKey.ToLowerInvariant();

        /// <summary>Size of one indexed special key group (Air0..Air255 and so on).</summary>
        internal const int SpecialGroupSize = byte.MaxValue + 1;

        internal static bool IsExactSpecial(SpecialKeyType type) => type >= MinExactSpecialKey;

        /// <summary>The KeyCode that stands for a special key. Exact special keys (the Any ones) ignore the index.</summary>
        public static KeyCode GetKeyCode(SpecialKeyType type, byte idx)
        {
            return (KeyCode)(IsExactSpecial(type) ? (int)type : (int)type + idx);
        }

        /// <summary>
        /// The name that the config parser reads back: "Space", "Air3", "FeverBound0", "AnyInput".
        /// Anything that is neither a real key nor a special key is "Unknown".
        /// </summary>
        public static string GetKeyName(this KeyCode keyCode)
        {
            if (Enum.IsDefined(keyCode))
            {
                return keyCode.ToString();
            }

            int value = (int)keyCode;
            if (value >= (int)MinExactSpecialKey)
            {
                var exact = (SpecialKeyType)value;
                return Enum.IsDefined(exact) ? exact.ToString() : UnknownKey;
            }

            int first = (int)MinIndexedSpecialKey;
            int offset = value - first;
            if (offset < 0)
            {
                return UnknownKey;
            }

            var group = (SpecialKeyType)(first + offset / SpecialGroupSize * SpecialGroupSize);
            if (!Enum.IsDefined(group) || IsExactSpecial(group))
            {
                return UnknownKey;
            }
            return group + (offset % SpecialGroupSize).ToString();
        }

        public static string[] GetKeyNames(params KeyCode[] keyCodes)
        {
            return GetKeyNames((IEnumerable<KeyCode>)keyCodes).ToArray();
        }

        public static IEnumerable<string> GetKeyNames(this IEnumerable<KeyCode> keyCodes)
        {
            foreach (var keyCode in keyCodes)
            {
                yield return GetKeyName(keyCode);
            }
        }

        public static string GetKeybindString(bool forceOrder, params KeyCode[] keyCodes)
        {
            return GetKeybindString(forceOrder, (IEnumerable<KeyCode>)keyCodes);
        }

        /// <summary>Config string for a set of keys: names separated by spaces, with a leading $ when order matters.</summary>
        public static string GetKeybindString(bool forceOrder, IEnumerable<KeyCode> keyCodes)
        {
            string result = string.Join(' ', GetKeyNames(keyCodes));
            if (result.Length == 0)
            {
                result = GetKeyName(KeyCode.None);
            }
            return forceOrder ? "$" + result : result;
        }
    }
}
