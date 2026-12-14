using UnityEngine;

namespace KeybindManager
{
    /// <summary>Keys that the owning mod sets from code.</summary>
    public sealed class ParserDummy : ParserDummyReadOnly
    {
        public ParserDummy(params KeyCode[] keys) : base(keys) { }

        public ParserDummy(bool forceOrder, params KeyCode[] keys) : base(forceOrder, keys) { }

        public void SetKeys(params KeyCode[] keys)
        {
            SetKeysInternal(keys);
        }

        public void SetKeys(bool forceOrder, params KeyCode[] keys)
        {
            SetKeysInternal(forceOrder, keys);
        }
    }
}
