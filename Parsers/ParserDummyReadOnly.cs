using System.Linq;
using UnityEngine;

namespace KeybindManager
{
    /// <summary>Holds fixed keys. Only code inside KeybindManager can change them (the game's own bindings use this).</summary>
    public class ParserDummyReadOnly : AbstractParser
    {
        public ParserDummyReadOnly(params KeyCode[] keys)
        {
            LastReloadSuccess = true;
            KeysInternal = keys.ToArray();
        }

        public ParserDummyReadOnly(bool forceOrder, params KeyCode[] keys) : this(keys)
        {
            _forceOrder = forceOrder;
        }

        internal void SetKeysInternal(params KeyCode[] keys)
        {
            var oldKeys = KeysInternal;
            KeysInternal = keys.ToArray();
            InvokeOnReload(oldKeys, null);
        }

        internal void SetKeysInternal(bool forceOrder, params KeyCode[] keys)
        {
            var oldForceOrder = _forceOrder;
            _forceOrder = forceOrder;
            if (keys == null)
            {
                InvokeOnReload(null, oldForceOrder);
                return;
            }
            var oldKeys = KeysInternal;
            KeysInternal = keys.ToArray();
            InvokeOnReload(oldKeys, oldForceOrder);
        }

        public override void Reload() { }
    }
}
