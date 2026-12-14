using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UnityEngine;

namespace KeybindManager
{
    public enum KeyState
    {
        None,
        Press,
        Hold,
        Release
    }

    /// <summary>
    /// The state of one key (or one group of keys) as of the current frame.
    /// Nothing is polled in the background: the state is worked out the first time it is asked for in a frame.
    /// </summary>
    public abstract class BasePressInfo
    {
        private KeyState _state = KeyState.None;
        private float _pressStartTime = -1;
        private int _frame = -1;
        private bool _updating;

        internal BasePressInfo() { }

        public KeyState State
        {
            get
            {
                Update();
                return _state;
            }
        }

        public bool IsPressed
        {
            get
            {
                Update();
                return _state == KeyState.Press || _state == KeyState.Hold;
            }
        }

        /// <summary>Real time (seconds since startup) of the frame the key went down, or -1 while it is up.</summary>
        public float PressStartTime
        {
            get
            {
                Update();
                return _pressStartTime;
            }
        }

        public abstract string ToString(bool forceOrder);

        public sealed override string ToString()
        {
            return ToString(false);
        }

        protected abstract bool PressCondition();

        internal void Update()
        {
            int frame = Time.frameCount;
            if (frame == _frame || _updating) return;

            _updating = true;
            try
            {
                bool pressed = PressCondition();
                _frame = frame;
                Advance(pressed);
            }
            finally
            {
                _updating = false;
            }
        }

        private void Advance(bool pressed)
        {
            if (pressed)
            {
                if (_state == KeyState.None || _state == KeyState.Release)
                {
                    _state = KeyState.Press;
                    _pressStartTime = Time.realtimeSinceStartup;
                }
                else
                {
                    _state = KeyState.Hold;
                }
                return;
            }

            if (_state == KeyState.Release)
            {
                _state = KeyState.None;
                _pressStartTime = -1;
            }
            else if (_state != KeyState.None)
            {
                _state = KeyState.Release;
            }
        }
    }

    public class PressInfo : BasePressInfo
    {
        internal PressInfo(KeyCode key) : base()
        {
            Key = key;
        }

        public virtual KeyCode Key { get; }

        public override string ToString(bool forceOrder)
        {
            return Utils.GetKeybindString(forceOrder, Key);
        }

        protected override bool PressCondition()
        {
            return Input.GetKey(Key);
        }
    }

    /// <summary>Stands in for KeyCode.None. Never pressed.</summary>
    public class NullPressInfo : PressInfo
    {
        internal NullPressInfo() : base(KeyCode.None) { }

        protected override bool PressCondition() => false;
    }

    /// <summary>A key that stands for a group of other keys.</summary>
    public abstract class SpecialPressInfo : BasePressInfo
    {
        protected readonly List<PressInfo> _pressedKeys = new List<PressInfo>();
        private readonly ReadOnlyCollection<PressInfo> _pressedView;

        internal SpecialPressInfo() : base()
        {
            _pressedView = _pressedKeys.AsReadOnly();
        }

        /// <summary>The real keys that make this one count as pressed right now.</summary>
        public ReadOnlyCollection<PressInfo> PressedKeys
        {
            get
            {
                Update();
                return _pressedView;
            }
        }

        public override string ToString(bool forceOrder)
        {
            Update();
            return Utils.GetKeybindString(forceOrder, _pressedKeys.OrderBy(x => x.PressStartTime).Select(x => x.Key));
        }

        protected abstract void UpdatePressedKeys();

        protected sealed override bool PressCondition()
        {
            UpdatePressedKeys();
            return _pressedKeys.Count != 0;
        }

        internal static SpecialPressInfo Create(SpecialKeyType specialKey, byte idx)
        {
            switch (specialKey)
            {
                case SpecialKeyType.Air: return new AirPressInfo(idx);
                case SpecialKeyType.AirBound: return new AirBoundPressInfo(idx);
                case SpecialKeyType.Ground: return new GroundPressInfo(idx);
                case SpecialKeyType.GroundBound: return new GroundBoundPressInfo(idx);
                case SpecialKeyType.Fever: return new FeverPressInfo(idx);
                case SpecialKeyType.FeverBound: return new FeverBoundPressInfo(idx);
                case SpecialKeyType.AnyInput: return new AnyInputPressInfo();
                case SpecialKeyType.AnyKeyboard: return new AnyKeyboardPressInfo();
                case SpecialKeyType.AnyController: return new AnyControllerPressInfo();
                case SpecialKeyType.AnyMouse: return new AnyMousePressInfo();
                case SpecialKeyType.AnyNoMouse: return new AnyNoMousePressInfo();
                default: throw new System.ArgumentException($"unhandled enum value ({(int)specialKey})", nameof(specialKey));
            }
        }

        /// <summary>The first key of a listener, if it is a real key and it is down.</summary>
        protected void AddIfPressed(KeybindListener listener)
        {
            if (listener.PressInfos.Count == 0) return;
            if (listener.PressInfos[0] is PressInfo info && info.IsPressed)
            {
                _pressedKeys.Add(info);
            }
        }
    }

    public abstract class BaseSourcedPressInfo : SpecialPressInfo
    {
        internal BaseSourcedPressInfo() : base() { }

        public virtual IDictionary<KeyCode, BasePressInfo> PressInfoSource => KeybindListener._pressInfoDict;
    }

    public abstract class BaseCodeTargetedPressInfo : BaseSourcedPressInfo
    {
        internal BaseCodeTargetedPressInfo() : base() { }

        public abstract IList<KeyCode> TargetCollection { get; }
    }

    public abstract class BaseListenerTargetedPressInfo : BaseSourcedPressInfo
    {
        internal BaseListenerTargetedPressInfo() : base() { }

        public abstract IList<KeybindListener> TargetCollection { get; }
    }

    public abstract class BaseKeyRefPressInfo : BaseSourcedPressInfo
    {
        internal BaseKeyRefPressInfo() : base() { }

        public abstract KeybindListener Target { get; }

        protected override void UpdatePressedKeys()
        {
            _pressedKeys.Clear();
            AddIfPressed(Target);
        }
    }

    /// <summary>The Nth keybind of a game list (1 based), or all of them for 0.</summary>
    public abstract class BaseIndexedPressInfo : BaseListenerTargetedPressInfo
    {
        internal BaseIndexedPressInfo(byte idx) : base()
        {
            KeyIdx = idx;
        }

        public byte KeyIdx { get; protected set; }

        protected override void UpdatePressedKeys()
        {
            _pressedKeys.Clear();
            var targets = TargetCollection;
            if (KeyIdx != 0)
            {
                int index = KeyIdx - 1;
                if (index < targets.Count)
                {
                    AddIfPressed(targets[index]);
                }
                return;
            }
            for (int i = 0; i < targets.Count; i++)
            {
                AddIfPressed(targets[i]);
            }
        }
    }

    /// <summary>Like the indexed one, but unbound keybinds are not counted when picking the Nth.</summary>
    public abstract class BaseIndexedFilteredPressInfo : BaseIndexedPressInfo
    {
        internal BaseIndexedFilteredPressInfo(byte idx) : base(idx) { }

        public abstract IList<KeybindListener> UnfilteredTarget { get; }

        public override IList<KeybindListener> TargetCollection
        {
            get
            {
                var result = new List<KeybindListener>();
                foreach (var listener in UnfilteredTarget)
                {
                    var keys = listener.KeysInternal;
                    if (keys.Length != 0 && keys[0] != KeyCode.None)
                    {
                        result.Add(listener);
                    }
                }
                return result;
            }
        }
    }

    public sealed class AirPressInfo : BaseIndexedPressInfo
    {
        internal AirPressInfo(byte idx) : base(idx) { }
        public override IList<KeybindListener> TargetCollection => MDKeybinds.AirKeybinds;
    }

    public sealed class AirBoundPressInfo : BaseIndexedFilteredPressInfo
    {
        internal AirBoundPressInfo(byte idx) : base(idx) { }
        public override IList<KeybindListener> UnfilteredTarget => MDKeybinds.AirKeybinds;
    }

    public sealed class GroundPressInfo : BaseIndexedPressInfo
    {
        internal GroundPressInfo(byte idx) : base(idx) { }
        public override IList<KeybindListener> TargetCollection => MDKeybinds.GroundKeybinds;
    }

    public sealed class GroundBoundPressInfo : BaseIndexedFilteredPressInfo
    {
        internal GroundBoundPressInfo(byte idx) : base(idx) { }
        public override IList<KeybindListener> UnfilteredTarget => MDKeybinds.GroundKeybinds;
    }

    public sealed class FeverPressInfo : BaseIndexedPressInfo
    {
        internal FeverPressInfo(byte idx) : base(idx) { }
        public override IList<KeybindListener> TargetCollection => MDKeybinds.FeverKeybinds;
    }

    public sealed class FeverBoundPressInfo : BaseIndexedFilteredPressInfo
    {
        internal FeverBoundPressInfo(byte idx) : base(idx) { }
        public override IList<KeybindListener> UnfilteredTarget => MDKeybinds.FeverKeybinds;
    }

    /// <summary>Pressed while any key of a fixed set is down.</summary>
    public abstract class CollectionAnyPressInfo : BaseCodeTargetedPressInfo
    {
        internal CollectionAnyPressInfo() : base() { }

        protected override void UpdatePressedKeys()
        {
            _pressedKeys.Clear();

            // Nothing is down at all in most frames, which saves checking hundreds of keys one by one.
            if (!Input.anyKey) return;

            var source = PressInfoSource;
            foreach (var key in TargetCollection)
            {
                if (source[key] is PressInfo info && info.IsPressed)
                {
                    _pressedKeys.Add(info);
                }
            }
        }
    }

    public sealed class AnyInputPressInfo : CollectionAnyPressInfo
    {
        internal AnyInputPressInfo() : base() { }
        public override IList<KeyCode> TargetCollection => KeybindListener._allKeysExceptNone;
    }

    public sealed class AnyKeyboardPressInfo : CollectionAnyPressInfo
    {
        internal AnyKeyboardPressInfo() : base() { }
        public override IList<KeyCode> TargetCollection => KeybindListener._keyboardKeys;
    }

    public sealed class AnyControllerPressInfo : CollectionAnyPressInfo
    {
        internal AnyControllerPressInfo() : base() { }
        public override IList<KeyCode> TargetCollection => KeybindListener._controllerKeys;
    }

    public sealed class AnyMousePressInfo : CollectionAnyPressInfo
    {
        internal AnyMousePressInfo() : base() { }
        public override IList<KeyCode> TargetCollection => KeybindListener._mouseKeys;
    }

    public sealed class AnyNoMousePressInfo : CollectionAnyPressInfo
    {
        internal AnyNoMousePressInfo() : base() { }
        public override IList<KeyCode> TargetCollection => KeybindListener._allKeysExceptMouse;
    }
}
