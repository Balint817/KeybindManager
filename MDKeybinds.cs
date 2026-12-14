using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using MelonLoader;
using UnityEngine;

namespace KeybindManager
{
    /// <summary>The keybinds from the game's own control settings.</summary>
    public static partial class MDKeybinds
    {
        private static readonly List<KeybindListener> _airKeybinds = new List<KeybindListener>();
        private static readonly List<KeybindListener> _groundKeybinds = new List<KeybindListener>();
        private static readonly List<KeybindListener> _feverKeybinds = new List<KeybindListener>();

        public static bool LastKeybindReloadSuccess { get; private set; }

        public static ReadOnlyCollection<KeybindListener> AirKeybinds { get; } = _airKeybinds.AsReadOnly();
        public static ReadOnlyCollection<KeybindListener> GroundKeybinds { get; } = _groundKeybinds.AsReadOnly();
        public static ReadOnlyCollection<KeybindListener> FeverKeybinds { get; } = _feverKeybinds.AsReadOnly();

        /// <summary>Raised after the game's bindings were read again, also when reading them failed.</summary>
        public static event Action OnReload;

        /// <summary>Makes the listener list match the keys, reusing listeners that already exist so their events stay connected.</summary>
        internal static void Apply(List<KeybindListener> target, IReadOnlyList<KeyCode> keys)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                if (i == target.Count)
                {
                    target.Add(new KeybindListener(new ParserDummyReadOnly(keys[i])));
                    continue;
                }
                var current = target[i].KeysInternal;
                if (current.Length == 1 && current[0] == keys[i]) continue;
                target[i].SetKeysInternal(keys[i]);
            }

            for (int i = target.Count - 1; i >= keys.Count; i--)
            {
                target[i].Dispose();
                target.RemoveAt(i);
            }
        }

        internal static void ApplyAll(IReadOnlyList<KeyCode> air, IReadOnlyList<KeyCode> ground, IReadOnlyList<KeyCode> fever)
        {
            LastKeybindReloadSuccess = false;
            Apply(_airKeybinds, air);
            Apply(_groundKeybinds, ground);
            Apply(_feverKeybinds, fever);
            LastKeybindReloadSuccess = true;
        }

        internal static void Failed()
        {
            LastKeybindReloadSuccess = false;
        }

        internal static void InvokeOnReload()
        {
            var handlers = OnReload;
            if (handlers == null) return;
            foreach (Action item in handlers.GetInvocationList())
            {
                try
                {
                    item();
                }
                catch (Exception ex)
                {
                    MelonLogger.Error(ex.ToString());
                }
            }
        }
    }
}
