using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using MelonLoader;
using UnityEngine;

namespace KeybindManager
{
    /// <summary>
    /// Watches one keybind (one or more keys that have to be down together) and raises OnPress / OnRelease.
    /// Dispose it when the mod no longer needs it. Listeners that are dropped without disposing stop being ticked once collected.
    /// </summary>
    public sealed class KeybindListener : ISafeDisposable
    {
        // Mouse0 = 323 ... Mouse6 = 329, joystick buttons start at 330.
        internal static readonly KeyCode[] _allKeysExceptNone;
        internal static readonly KeyCode[] _allKeysExceptMouse;
        internal static readonly KeyCode[] _mouseKeys;
        internal static readonly KeyCode[] _controllerKeys;
        internal static readonly KeyCode[] _keyboardKeys;
        internal static readonly Dictionary<KeyCode, BasePressInfo> _pressInfoDict;
        internal static readonly Dictionary<KeyCode, SpecialPressInfo> _specialKeyDict;

        public static readonly ReadOnlyDictionary<KeyCode, BasePressInfo> PressInfoDict;
        public static readonly ReadOnlyDictionary<KeyCode, SpecialPressInfo> SpecialKeyDict;

        private static readonly List<WeakReference<KeybindListener>> _instances = new List<WeakReference<KeybindListener>>();

        static KeybindListener()
        {
            _allKeysExceptNone = Enum.GetValues<KeyCode>().Distinct().Where(x => x != KeyCode.None).ToArray();
            _mouseKeys = Utils.Range(323, 329).Cast<KeyCode>().ToArray();
            _controllerKeys = _allKeysExceptNone.Where(x => (int)x >= 330).ToArray();
            _allKeysExceptMouse = _allKeysExceptNone.Except(_mouseKeys).ToArray();
            _keyboardKeys = _allKeysExceptNone.Except(_mouseKeys).Except(_controllerKeys).ToArray();

            _pressInfoDict = new Dictionary<KeyCode, BasePressInfo>();
            foreach (var key in _allKeysExceptNone)
            {
                _pressInfoDict[key] = new PressInfo(key);
            }
            _pressInfoDict[KeyCode.None] = new NullPressInfo();
            PressInfoDict = new ReadOnlyDictionary<KeyCode, BasePressInfo>(_pressInfoDict);

            _specialKeyDict = new Dictionary<KeyCode, SpecialPressInfo>();
            foreach (var type in Enum.GetValues<SpecialKeyType>())
            {
                int count = Utils.IsExactSpecial(type) ? 1 : Utils.SpecialGroupSize;
                for (int idx = 0; idx < count; idx++)
                {
                    _specialKeyDict[Utils.GetKeyCode(type, (byte)idx)] = SpecialPressInfo.Create(type, (byte)idx);
                }
            }
            SpecialKeyDict = new ReadOnlyDictionary<KeyCode, SpecialPressInfo>(_specialKeyDict);
        }

        private readonly List<BasePressInfo> _pressInfos = new List<BasePressInfo>();
        private AbstractParser _parser;
        private bool _ownsParser;
        private bool _isHeld;

        public KeybindListener(AbstractParser keybindParser)
        {
            PressInfos = _pressInfos.AsReadOnly();
            KeybindParser = keybindParser;
            _instances.Add(new WeakReference<KeybindListener>(this));
        }

        public KeybindListener(MelonPreferences_Entry<string> entry) : this(new MelonParser(entry)) { _ownsParser = true; }
        public KeybindListener(string defaultValue) : this(new StringParser(defaultValue)) { _ownsParser = true; }
        public KeybindListener(string value, string defaultValue) : this(new StringParser(value, defaultValue)) { _ownsParser = true; }
        public KeybindListener(params KeyCode[] keys) : this(new ParserDummy(keys)) { _ownsParser = true; }
        public KeybindListener(bool forceOrder, params KeyCode[] keys) : this(new ParserDummy(forceOrder, keys)) { _ownsParser = true; }

        public event Action<KeybindListener> OnPress;
        public event Action<KeybindListener> OnRelease;
        public event Action<KeybindListener> OnTick;

        public bool IsDisposed { get; private set; }

        /// <summary>The key states this keybind is made of, in the order of its keys.</summary>
        public ReadOnlyCollection<BasePressInfo> PressInfos { get; }

        public KeyCode[] Keys => _parser.Keys;
        public bool ForceOrder => _parser.ForceOrder;
        public bool LastReloadSuccess => _parser.LastReloadSuccess;
        internal KeyCode[] KeysInternal => _parser.KeysInternal;

        /// <summary>The preferences entry behind this listener. Only exists for listeners made from an entry.</summary>
        public MelonPreferences_Entry<string> Entry
        {
            get
            {
                if (_parser is MelonParser melon) return melon.Entry;
                throw new InvalidOperationException("this listener was not created from a preferences entry");
            }
        }

        /// <summary>True while the whole keybind is held. Raises OnPress and OnRelease when it changes.</summary>
        public bool IsHeld
        {
            get => _isHeld;
            private set
            {
                if (_isHeld == value) return;
                _isHeld = value;
                Raise(_isHeld ? OnPress : OnRelease);
            }
        }

        public AbstractParser KeybindParser
        {
            get
            {
                if (IsDisposed) throw new ObjectDisposedException(nameof(KeybindListener));
                return _parser;
            }
            set
            {
                if (IsDisposed) throw new ObjectDisposedException(nameof(KeybindListener));
                if (value == null) throw new ArgumentNullException(nameof(value));
                if (ReferenceEquals(_parser, value)) return;

                if (_parser != null)
                {
                    _parser.OnReload -= ReloadEvent;
                    if (_ownsParser && _parser is ISafeDisposable owned) owned.Dispose();
                }
                _ownsParser = false;
                _parser = value;
                _parser.OnReload += ReloadEvent;
                Reload();
            }
        }

        public void SetKeys(params KeyCode[] keys)
        {
            if (_parser is ParserDummy dummy)
            {
                dummy.SetKeys(keys);
                return;
            }
            throw new MethodAccessException("the keys of this listener are not set from code");
        }

        public void SetKeys(bool forceOrder, params KeyCode[] keys)
        {
            if (_parser is ParserDummy dummy)
            {
                dummy.SetKeys(forceOrder, keys);
                return;
            }
            throw new MethodAccessException("the keys of this listener are not set from code");
        }

        internal void SetKeysInternal(params KeyCode[] keys)
        {
            if (_parser is ParserDummyReadOnly parser)
            {
                parser.SetKeysInternal(keys);
                return;
            }
            throw new InvalidOperationException($"the assigned parser doesn't inherit from {nameof(ParserDummyReadOnly)}");
        }

        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            OnPress = null;
            OnRelease = null;
            OnTick = null;
            if (_parser != null)
            {
                _parser.OnReload -= ReloadEvent;
                if (_ownsParser && _parser is ISafeDisposable owned) owned.Dispose();
            }
            _parser = null;
        }

        public override string ToString()
        {
            return IsDisposed ? "(disposed)" : Utils.GetKeybindString(ForceOrder, KeysInternal);
        }

        /// <summary>Runs once per frame from the mod's update. Only listeners that still exist do any work.</summary>
        internal static void UpdateAll()
        {
            for (int i = _instances.Count - 1; i >= 0; i--)
            {
                if (_instances[i].TryGetTarget(out var listener) && !listener.IsDisposed)
                {
                    continue;
                }
                _instances.RemoveAt(i);
            }

            // Listeners may create or dispose other listeners from their events, so walk a copy.
            var snapshot = new List<KeybindListener>(_instances.Count);
            foreach (var reference in _instances)
            {
                if (reference.TryGetTarget(out var listener)) snapshot.Add(listener);
            }
            foreach (var listener in snapshot)
            {
                if (!listener.IsDisposed) listener.Tick();
            }
        }

        private void Tick()
        {
            if (ForceOrder) CheckOrdered();
            else CheckUnordered();
            Raise(OnTick);
        }

        private void CheckUnordered()
        {
            IsHeld = _pressInfos.Count != 0 && _pressInfos.All(x => x.IsPressed);
        }

        private void CheckOrdered()
        {
            int count = _pressInfos.Count;
            if (count == 0)
            {
                IsHeld = false;
                return;
            }
            if (count == 1)
            {
                IsHeld = _pressInfos[0].IsPressed;
                return;
            }

            // Press times are taken from the frame a key is first looked at, so every key has to be looked at every frame.
            foreach (var info in _pressInfos) info.Update();

            if (IsHeld)
            {
                // Once the combination is complete, only letting go of a key can end it.
                if (_pressInfos.Any(x => !x.IsPressed)) IsHeld = false;
                return;
            }

            var previous = _pressInfos[0];
            if (!previous.IsPressed) return;
            for (int i = 1; i < count; i++)
            {
                var current = _pressInfos[i];
                if (!current.IsPressed || current.PressStartTime < previous.PressStartTime) return;
                previous = current;
            }
            IsHeld = true;
        }

        private void ReloadEvent(AbstractParser parser, KeyCode[] oldKeys, bool? oldForceOrder)
        {
            if (oldKeys == null && oldForceOrder == null) return;
            if (!parser.LastReloadSuccess) return;
            Reload();
        }

        private void Reload()
        {
            IsHeld = false;
            _pressInfos.Clear();
            foreach (var key in KeysInternal)
            {
                if (_pressInfoDict.TryGetValue(key, out BasePressInfo info))
                {
                    _pressInfos.Add(info);
                }
                else if (_specialKeyDict.TryGetValue(key, out SpecialPressInfo special))
                {
                    _pressInfos.Add(special);
                }
                else
                {
                    // A key code this version does not know. Treat the whole keybind as unbound.
                    _pressInfos.Clear();
                    _pressInfos.Add(_pressInfoDict[KeyCode.None]);
                    break;
                }
            }
        }

        private void Raise(Action<KeybindListener> handlers)
        {
            if (handlers == null) return;
            foreach (Action<KeybindListener> item in handlers.GetInvocationList())
            {
                try
                {
                    item(this);
                }
                catch (Exception ex)
                {
                    MelonLogger.Error(ex.ToString());
                }
            }
        }
    }
}
