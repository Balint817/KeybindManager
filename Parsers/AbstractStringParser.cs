using System;
using System.Collections.Generic;
using System.Linq;
using KeybindManager.Parsers;
using MelonLoader;
using UnityEngine;

namespace KeybindManager
{
    /// <summary>
    /// Reads keys from text like "LeftControl S", "$LeftShift A" (the dollar sign means the order matters) or "Air1 Space".
    /// Names are not case sensitive.
    /// </summary>
    public abstract class AbstractStringParser : AbstractParser, IOrderToggleableParser
    {
        private static readonly Dictionary<string, KeyCode> KeyNames = BuildLookup<KeyCode>();
        private static readonly Dictionary<string, SpecialKeyType> SpecialNames = BuildLookup<SpecialKeyType>();

        private bool _ignoreForceOrder;

        private static Dictionary<string, T> BuildLookup<T>() where T : struct, Enum
        {
            var result = new Dictionary<string, T>();
            foreach (var pair in Utils.GetNameValuePairs<T>())
            {
                result[pair.Key.ToLowerInvariant()] = pair.Value;
            }
            return result;
        }

        public abstract string Value { get; set; }
        public abstract string DefaultValue { get; set; }

        /// <summary>When true the keys are checked in any order, even if the string starts with a dollar sign.</summary>
        public bool IgnoreForceOrder
        {
            get => _ignoreForceOrder;
            set
            {
                if (value == _ignoreForceOrder) return;
                bool oldForceOrder = ForceOrder;
                _ignoreForceOrder = value;
                if (ForceOrder != oldForceOrder)
                {
                    InvokeOnReload(null, oldForceOrder);
                }
            }
        }

        public override bool ForceOrder => !_ignoreForceOrder && _forceOrder;

        /// <summary>Reads one key name. Special keys look like "Air2", "GroundBound0" or "AnyInput".</summary>
        public static bool TryParse(string keyName, out KeyCode result)
        {
            result = KeyCode.None;
            if (string.IsNullOrEmpty(keyName)) return false;

            keyName = keyName.ToLowerInvariant();
            if (KeyNames.TryGetValue(keyName, out result))
            {
                return true;
            }
            if (keyName == Utils.UnknownKeyLower)
            {
                result = KeyCode.None;
                return true;
            }

            foreach (var pair in SpecialNames)
            {
                string prefix = pair.Key;
                if (!keyName.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                if (keyName.Length == prefix.Length)
                {
                    // Only the Any keys stand alone. The indexed ones need a number.
                    if (!Utils.IsExactSpecial(pair.Value)) continue;
                    result = Utils.GetKeyCode(pair.Value, 0);
                    return true;
                }

                // "airbound1" also starts with "air", so a failed number is not the end of the search.
                if (Utils.IsExactSpecial(pair.Value) || !byte.TryParse(keyName.Substring(prefix.Length), out byte index))
                {
                    continue;
                }
                result = Utils.GetKeyCode(pair.Value, index);
                return true;
            }

            result = KeyCode.None;
            return false;
        }

        /// <summary>
        /// Reads a whole keybind string. An empty string is a valid, empty keybind.
        /// On failure, <paramref name="error"/> says what was wrong.
        /// </summary>
        public static bool TryParseKeybind(string text, out KeyCode[] keys, out bool forceOrder, out string error)
        {
            keys = EmptyKeys;
            forceOrder = false;
            error = null;

            string trimmed = text?.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                return true;
            }

            if (trimmed[0] == '$')
            {
                forceOrder = true;
                trimmed = trimmed.Substring(1);
            }

            var parsed = new List<KeyCode>();
            foreach (string name in trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (!TryParse(name, out KeyCode key))
                {
                    keys = EmptyKeys;
                    forceOrder = false;
                    error = $"unknown key \"{name}\"";
                    return false;
                }
                parsed.Add(key);
            }

            if (forceOrder && parsed.Count == 0)
            {
                forceOrder = false;
                error = "nothing after the order marker";
                return false;
            }

            keys = parsed.ToArray();
            return true;
        }

        public override void Reload()
        {
            var oldKeys = KeysInternal;
            bool oldForceOrder = _forceOrder;

            if (TryParseKeybind(Value, out KeyCode[] keys, out bool forceOrder, out string error))
            {
                KeysInternal = keys;
                _forceOrder = forceOrder;
                LastReloadSuccess = true;
                InvokeOnReload(oldKeys, oldForceOrder);
                return;
            }

            LastReloadSuccess = false;
            if (Value == DefaultValue)
            {
                MelonLogger.Error($"Could not read the default keybind \"{DefaultValue}\" ({error}). This is a bug in the mod that uses it.");
                InvokeOnReload(null, null);
                return;
            }

            MelonLogger.Error($"Could not read the keybind \"{Value}\" ({error}), using the default \"{DefaultValue}\" instead.");
            Value = DefaultValue; // the setter reloads
        }
    }
}
